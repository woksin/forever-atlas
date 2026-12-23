// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SectionCompleteness } from '../Accounts/Import/SectionCompleteness.ts';
import { designText } from './designText.ts';
import { isOlderThanLimit } from './evidence.ts';

/** Presentation only: formats a copper amount as gold/silver/copper. Summation happens server-side. */
export const formatCopper = (copper: number, locale: string | undefined): string => {
    const gold = Math.floor(copper / 10000);
    const silver = Math.floor((copper % 10000) / 100);
    const rest = copper % 100;
    return `${new Intl.NumberFormat(locale ?? 'en-US').format(gold)}g ${silver}s ${rest}c`;
};

const relativeUnits = [
    { seconds: 86400, unit: 'day', compact: 'd' },
    { seconds: 3600, unit: 'hour', compact: 'h' },
    { seconds: 60, unit: 'minute', compact: 'm' },
] as const;

/** Relative time such as "3d ago"; "just now" below a minute. */
export const formatRelative = (value: Date | string | undefined, now: Date = new Date(), activeLocale: string | undefined): string => {
    const locale = activeLocale ?? 'en';
    const { time } = designText.forLocale(locale);
    if (!value) return time.never;
    const seconds = Math.max(0, Math.floor((now.getTime() - new Date(value).getTime()) / 1000));
    const unit = relativeUnits.find(unit => seconds >= unit.seconds);
    if (!unit) return time.justNow;
    const elapsed = Math.floor(seconds / unit.seconds);
    // Intl's English relative dates are not as compact as the existing `3d ago` display.
    if (new Intl.Locale(locale).language === 'en') {
        const value = new Intl.NumberFormat(locale, { useGrouping: false }).format(elapsed);
        return time.compactPast.replace('{value}', value).replace('{unit}', unit.compact);
    }
    return new Intl.RelativeTimeFormat(locale, { style: 'short' }).format(-elapsed, unit.unit);
};

/** Mirrors the server's seven day rule for the Stale chip; the Today count itself is computed server-side. The limit lives in evidence.ts. */
export const isStale = (observedAt: Date | string, now: Date = new Date()): boolean =>
    isOlderThanLimit(observedAt, now, 'characterSection');

export const completenessLabel = (completeness: SectionCompleteness | undefined, locale = 'en'): string => {
    const { evidence } = designText.forLocale(locale);
    switch (completeness) {
        case SectionCompleteness.complete: return evidence.complete;
        case SectionCompleteness.partial: return evidence.partial;
        default: return evidence.unknown;
    }
};
