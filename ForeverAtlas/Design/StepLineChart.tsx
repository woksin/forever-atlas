// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { ChartAlternative } from './ChartAlternative';
import type { ChartSample } from './chartSummary';
import { chartText } from './chartText';
import { recentStepSamples, stepLinePath } from './stepLinePath';
import { stepLineText } from './stepLineText';
import './StepLineChart.css';

interface StepLineChartProps {
    label: string;
    valueLabel: string;
    samples: readonly ChartSample[];
    formatValue?: (value: number) => string;
}

/** A step between consecutive reported values, never across a missing observation. */
export const StepLineChart = ({ label, valueLabel, samples, formatValue }: StepLineChartProps) => {
    const text = useTranslation(stepLineText);
    const chart = useTranslation(chartText);
    const { fill, instant, number } = useMessageFormat();
    const format = formatValue ?? number;
    const recent = recentStepSamples(samples);
    const observed = recent.flatMap(({ at, value }) => value == null ? [] : [{ at, value }]);
    const latest = observed[observed.length - 1];
    const values = observed.map(({ value }) => value);
    const { path, points } = stepLinePath(recent, 480, 100);
    const summary = latest ? fill(text.summary, {
        latest: format(latest.value), date: instant(new Date(latest.at)), low: format(Math.min(...values)), high: format(Math.max(...values)),
    }) : chart.noData;

    return (
        <ChartAlternative label={label} summary={summary} columns={[chart.time, valueLabel]}
            rows={recent.map(({ at, value }) => [instant(new Date(at)), value == null ? text.gap : format(value)])}
            note={recent.some(({ value }) => value == null) ? `${text.window} ${chart.gapsNote}` : text.window}>
            {latest && <svg className='atlas-step-line-chart' viewBox='-6 -6 492 112' role='img' aria-label={label}>
                <path d={path} fill='none' stroke='currentColor' strokeWidth='2' />
                {points.map(({ at, x, y }) => <circle key={at} cx={x} cy={y} r='3' fill='currentColor' />)}
            </svg>}
        </ChartAlternative>
    );
};
