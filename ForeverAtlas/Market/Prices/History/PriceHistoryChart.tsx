// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, ToggleButton, ToggleButtonGroup, Typography, useTheme } from '@mui/material';
import type { HistoryPoint } from './History';
import type { ChartPriceBucket } from './ChartHistory';
import { ChartRange } from './ChartRange';
import { usePricesLabels } from '../usePricesLabels';
import type { BuildMarker } from '../../../Accounts/Import/BuildMarkers/BuildMarkers';
import { BuildMarkerLines } from '../../../Accounts/Import/BuildMarkers/BuildMarkerLines';
import { BuildMarkerNotes } from '../../../Accounts/Import/BuildMarkers/BuildMarkerNotes';
import { ChartAlternative } from '../../../Design/ChartAlternative';
import { chartText } from '../../../Design/chartText';
import { summarizeSeries } from '../../../Design/chartSummary';
import { ChartAnnotationMarks, ChartAnnotationNotes, useChartAnnotations, type ChartAnnotationScope } from './ChartAnnotations';

export interface PriceHistoryChartProps {
    points: HistoryPoint[];
    buckets: ChartPriceBucket[];
    isFixture: boolean;
    markers: readonly BuildMarker[];
    annotationScope?: ChartAnnotationScope;
}

const width = 880;
const height = 300;
const margin = { top: 16, right: 16, bottom: 34, left: 84 };
const plotWidth = width - margin.left - margin.right;
const plotHeight = height - margin.top - margin.bottom;
const rangeMs: Record<ChartRange, number | undefined> = {
    [ChartRange.Day]: 24 * 3600 * 1000,
    [ChartRange.Week]: 7 * 24 * 3600 * 1000,
    [ChartRange.All]: undefined,
};

interface Sample {
    time: number;
    value?: number;
}

const median = (values: number[]): number | undefined => {
    if (values.length === 0) return undefined;
    const sorted = [...values].sort((a, b) => a - b);
    return sorted[Math.floor(sorted.length / 2)];
};

/**
 * Splits a series into drawable runs. A run ends where a value is missing or where two observations are further apart than
 * twice the usual interval, so a period without data is drawn as a gap and never as a line through it or a drop to zero.
 */
const runsOf = (samples: Sample[], maxGapMs: number): { time: number; value: number }[][] => {
    const runs: { time: number; value: number }[][] = [];
    let current: { time: number; value: number }[] = [];
    let previousTime: number | undefined;
    for (const sample of samples) {
        const broken = sample.value === undefined || (previousTime !== undefined && sample.time - previousTime > maxGapMs);
        if (broken && current.length > 0) { runs.push(current); current = []; }
        if (sample.value !== undefined) current.push({ time: sample.time, value: sample.value });
        previousTime = sample.time;
    }
    if (current.length > 0) runs.push(current);
    return runs;
};

const chartModel = (points: HistoryPoint[], buckets: ChartPriceBucket[], range: ChartRange) => {
    const all = points.map(point => ({ time: new Date(point.observedAt).getTime(), ask: point.minAskCopper ?? undefined, mid: point.medianAskCopper ?? undefined }))
        .filter(point => !Number.isNaN(point.time)).sort((a, b) => a.time - b.time);
    const aggregates = buckets.map(bucket => ({ bucket, time: new Date(bucket.lastObservedAt).getTime(), start: new Date(bucket.start).getTime() }));
    if (all.length === 0 && aggregates.length === 0) return undefined;
    const end = aggregates.reduce((latest, point) => Math.max(latest, point.time), all[all.length - 1]?.time ?? -Infinity);
    const span = rangeMs[range];
    const cutoff = span === undefined ? -Infinity : end - span;
    const visible = all.filter(point => point.time >= cutoff);
    const visibleBuckets = aggregates.filter(point => point.time >= cutoff);
    const values = [
        ...visible.flatMap(point => [point.ask, point.mid]),
        ...visibleBuckets.flatMap(({ bucket }) => [bucket.lowCopper, bucket.highCopper]),
    ].filter((value): value is number => value != null);
    const intervals = visible.slice(1).map((point, index) => point.time - visible[index].time);
    const maxGap = (median(intervals) ?? 0) * 2 || Number.MAX_SAFE_INTEGER;
    const start = visibleBuckets.reduce((earliest, point) => Math.min(earliest, Math.max(point.start, cutoff)), visible[0]?.time ?? end);
    const x = (time: number) => margin.left + (end === start ? plotWidth / 2 : ((time - start) / (end - start)) * plotWidth);
    if (values.length === 0) return { visible, visibleBuckets, start, end, x, empty: true as const };

    // The value axis is fitted to the observed prices and does not start at zero; the axis labels say so.
    const low = values.reduce((lowest, value) => Math.min(lowest, value));
    const high = values.reduce((highest, value) => Math.max(highest, value));
    const pad = Math.max(1, (high - low) * 0.08);
    const min = Math.max(0, low - pad);
    const max = high + pad;
    const y = (value: number) => margin.top + plotHeight - ((value - min) / (max - min)) * plotHeight;
    const path = (runs: { time: number; value: number }[][]) => runs.filter(run => run.length > 1)
        .map(run => run.map((sample, index) => `${index === 0 ? 'M' : 'L'}${x(sample.time).toFixed(1)},${y(sample.value).toFixed(1)}`).join(' ')).join(' ');
    const askRuns = runsOf(visible.map(point => ({ time: point.time, value: point.ask })), maxGap);
    const midRuns = runsOf(visible.map(point => ({ time: point.time, value: point.mid })), maxGap);
    return {
        visible, visibleBuckets, start, end, empty: false as const, min, max, x, y,
        askPath: path(askRuns),
        midPath: path(midRuns),
        // A single observation between two gaps has no line to belong to, so it is drawn as a dot.
        lone: askRuns.filter(run => run.length === 1).map(run => run[0]),
        unlisted: visible.filter(point => point.ask === undefined),
        ticks: [0, 0.25, 0.5, 0.75, 1].map(share => min + (max - min) * share),
        priced: visible.filter(point => point.ask !== undefined).length,
    };
};

interface BucketMarkerProps {
    x: number;
    y: (price: number) => number;
    bucket: ChartPriceBucket;
    color: string;
    description: string;
}

const BucketMarker = ({ x, y, bucket, color, description }: BucketMarkerProps) => {
    if (bucket.lowCopper == null || bucket.highCopper == null) {
        return <circle cx={x} cy={margin.top + plotHeight - 4} r={3} fill='none' stroke={color}><title>{description}</title></circle>;
    }
    const top = y(bucket.highCopper);
    const bottom = y(bucket.lowCopper);
    return <g stroke={color} strokeWidth={2}>
        <title>{description}</title>
        <line x1={x} x2={x} y1={top} y2={bottom} />
        <line x1={x - 3} x2={x + 3} y1={top} y2={top} />
        <line x1={x - 3} x2={x + 3} y1={bottom} y2={bottom} />
    </g>;
};

/** Price history as plain SVG: minimum ask and snapshot median over time, with gaps left open. */
export const PriceHistoryChart = ({ points, buckets, isFixture, markers, annotationScope }: PriceHistoryChartProps) => {
    const theme = useTheme();
    const { text, format, relative, price: formatPrice, dateTime: formatDateTime } = usePricesLabels();
    const [range, setRange] = useState(ChartRange.Week);
    const alternative = useTranslation(chartText);

    const model = useMemo(() => chartModel(points, buckets, range), [points, buckets, range]);
    const annotations = useChartAnnotations(isFixture ? undefined : annotationScope, model);

    const hasBuckets = (model?.visibleBuckets.length ?? 0) > 0;
    const describeBucket = (bucket: ChartPriceBucket) => format.fill(text.chart.bucketDetails, {
        source: bucket.providerId,
        start: formatDateTime(bucket.start),
        end: formatDateTime(bucket.end),
        size: bucket.bucketHours === 1 ? text.chart.hourBucket : text.chart.dayBucket,
        age: relative(bucket.lastObservedAt),
        prices: bucket.lowCopper == null || bucket.highCopper == null
            ? text.chart.nothingListed : `${formatPrice(bucket.lowCopper)} – ${formatPrice(bucket.highCopper)}`,
    });
    const summary = model && model.visible.length > 0 ? summarizeSeries({
        samples: model.visible.map(point => ({ at: point.time, value: point.ask })), text: alternative, formatValue: formatPrice,
        formatTime: time => formatDateTime(new Date(time)), locale: format.locale,
    }) : hasBuckets ? text.chart.aggregates : alternative.noData;
    const tableRows = model ? [
        ...model.visible.map(point => ({ time: point.time, cells: [
            formatDateTime(new Date(point.time)),
            point.ask === undefined ? text.chart.nothingListed : formatPrice(point.ask),
            point.mid === undefined ? alternative.notPublished : formatPrice(point.mid),
            ...(hasBuckets ? [''] : []),
        ] })),
        ...model.visibleBuckets.map(({ time, bucket }) => ({ time, cells: [
            formatDateTime(new Date(time)), alternative.notPublished, alternative.notPublished, describeBucket(bucket),
        ] })),
    ].sort((a, b) => a.time - b.time).map(row => row.cells) : [];
    const columns = [alternative.time, text.chart.minimumAsk, text.chart.snapshotMedian, ...(hasBuckets ? [text.chart.aggregates] : [])];
    const askColor = theme.palette.primary.main;
    const midColor = theme.palette.text.secondary;
    const aggregateColor = theme.palette.secondary.main;

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 2, flexWrap: 'wrap' }}>
                <ToggleButtonGroup size='small' exclusive value={range} onChange={(_, next: ChartRange | null) => { if (next) setRange(next); }} aria-label={text.chart.range}>
                    <ToggleButton value={ChartRange.Day}>{text.chart.rangeDay}</ToggleButton>
                    <ToggleButton value={ChartRange.Week}>{text.chart.rangeWeek}</ToggleButton>
                    <ToggleButton value={ChartRange.All}>{text.chart.rangeAll}</ToggleButton>
                </ToggleButtonGroup>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
                    <Box sx={{ width: 18, height: 0, borderTop: `2px solid ${askColor}` }} /><Typography variant='caption'>{text.chart.minimumAsk}</Typography>
                </Box>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
                    <Box sx={{ width: 18, height: 0, borderTop: `2px dashed ${midColor}` }} /><Typography variant='caption'>{text.chart.snapshotMedian}</Typography>
                </Box>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
                    <Box sx={{ width: 2, height: 10, bgcolor: 'warning.main' }} /><Typography variant='caption'>{text.chart.nothingListed}</Typography>
                </Box>
                {hasBuckets && <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.75 }}>
                    <Box sx={{ width: 2, height: 10, bgcolor: aggregateColor }} /><Typography variant='caption'>{text.chart.aggregates}</Typography>
                </Box>}
            </Box>
            {!model ? <Typography color='text.secondary'>{text.chart.noHistory}</Typography> : (
                <ChartAlternative label={`${text.chart.minimumAsk} / ${text.chart.snapshotMedian}`} summary={summary} columns={columns} rows={tableRows}>
                    <Box component='svg' viewBox={`0 0 ${width} ${height}`} role='img'
                        aria-label={hasBuckets ? text.chart.ariaAggregated : model.empty
                            ? text.chart.ariaEmpty
                            : format.fill(text.chart.aria, {
                                fixture: isFixture ? text.chart.ariaFixture : '', start: formatDateTime(new Date(model.start)), end: formatDateTime(new Date(model.end)),
                                count: model.priced, low: formatPrice(model.min), high: formatPrice(model.max),
                            })}
                        sx={{ width: '100%', height: 'auto', maxHeight: 360, display: 'block' }}>
                        {!model.empty && model.ticks.map(tick => (
                            <g key={tick}>
                                <line x1={margin.left} x2={width - margin.right} y1={model.y(tick)} y2={model.y(tick)} stroke={theme.palette.divider} strokeWidth={1} />
                                <text x={margin.left - 8} y={model.y(tick) + 4} textAnchor='end' fontSize={11} fill={theme.palette.text.secondary}>{formatPrice(tick)}</text>
                            </g>
                        ))}
                        <BuildMarkerLines markers={markers} from={model.start} through={model.end} x={model.x}
                            top={margin.top} bottom={height - margin.bottom} />
                        <text x={margin.left} y={height - 10} fontSize={11} fill={theme.palette.text.secondary}>{formatDateTime(new Date(model.start))}</text>
                        <text x={width - margin.right} y={height - 10} textAnchor='end' fontSize={11} fill={theme.palette.text.secondary}>{formatDateTime(new Date(model.end))}</text>
                        {!model.empty && (
                            <>
                                <path d={model.midPath} fill='none' stroke={midColor} strokeWidth={1.5} strokeDasharray='5 4' />
                                <path d={model.askPath} fill='none' stroke={askColor} strokeWidth={2} />
                                {model.visibleBuckets.map(({ time, bucket }) => (
                                    <BucketMarker key={`${bucket.providerId}-${time}-${bucket.bucketHours}`} x={model.x(time)} y={model.y}
                                        bucket={bucket} color={aggregateColor} description={describeBucket(bucket)} />
                                ))}
                                {model.lone.map(sample => <circle key={`${sample.time}-${sample.value}`} cx={model.x(sample.time)} cy={model.y(sample.value)} r={2.5} fill={askColor} />)}
                                {model.unlisted.map(point => (
                                    <line key={point.time} x1={model.x(point.time)} x2={model.x(point.time)} y1={margin.top + plotHeight - 10} y2={margin.top + plotHeight} stroke={theme.palette.warning.main} strokeWidth={2}>
                                        <title>{format.fill(text.chart.unlistedPoint, { time: formatDateTime(new Date(point.time)) })}</title>
                                    </line>
                                ))}
                            </>
                        )}
                        <ChartAnnotationMarks rows={annotations.rows} x={model.x} top={margin.top} bottom={height - margin.bottom}
                            priceScale={model.empty ? undefined : model} />
                        {model.empty && <text x={width / 2} y={height / 2} textAnchor='middle' fontSize={13} fill={theme.palette.text.secondary}>{text.chart.emptyInRange}</text>}
                    </Box>
                    <Typography variant='caption' color='text.secondary'>
                        {format.fill(text.chart.note, { count: model.visible.length })}
                        {isFixture ? text.chart.fixtureNote : ''}
                    </Typography>
                    <BuildMarkerNotes markers={markers} from={model.start} through={model.end} />
                    <ChartAnnotationNotes {...annotations} />
                </ChartAlternative>
            )}
        </Box>
    );
};
