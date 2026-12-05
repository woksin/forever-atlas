// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatRelative } from './format';
import { fillTemplate } from '../Localization/fillTemplate';

export interface ChartSample { at: number; value: number | null | undefined }

export interface ChartSummaryText {
    noData: string;
    tooFew: string;
    summary: string;
    rose: string;
    fell: string;
    flat: string;
}

export interface ChartSummaryOptions {
    samples: readonly ChartSample[];
    text: ChartSummaryText;
    formatValue: (value: number) => string;
    formatTime: (at: number) => string;
    locale?: string;
    now?: Date;
}

/** Movement below this share of the first value is described as unchanged. */
const flatShare = 0.02;
/** A trend is only described from this many valued points. */
const minimumPoints = 3;

/**
 * Words for a series: latest value and age, range, and direction over the period. Says "no data" or "too few points"
 * instead of a trend when history is thin. Samples without a value are ignored, never counted as zero.
 */
export const summarizeSeries = ({ samples, text, formatValue, formatTime, locale = 'en', now = new Date() }: ChartSummaryOptions): string => {
    const valued = samples.filter((sample): sample is { at: number; value: number } => sample.value != null && !Number.isNaN(sample.at))
        .sort((a, b) => a.at - b.at);
    if (valued.length === 0) return text.noData;
    const first = valued[0];
    const latest = valued[valued.length - 1];
    const age = formatRelative(new Date(latest.at), now, locale);
    if (valued.length < minimumPoints) {
        return fillTemplate(text.tooFew, { count: valued.length, latest: formatValue(latest.value), age });
    }
    const values = valued.map(sample => sample.value);
    const change = first.value === 0 ? 0 : (latest.value - first.value) / Math.abs(first.value);
    const percent = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 }).format(Math.abs(change) * 100);
    const direction = Math.abs(change) < flatShare ? text.flat : fillTemplate(change > 0 ? text.rose : text.fell, { percent });
    return fillTemplate(text.summary, {
        latest: formatValue(latest.value), age, low: formatValue(Math.min(...values)), high: formatValue(Math.max(...values)),
        start: formatTime(first.at), end: formatTime(latest.at), count: valued.length, direction,
    });
};
