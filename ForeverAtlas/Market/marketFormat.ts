// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { assessEvidenceAge, stalenessLimits, type EvidenceAgeHours } from '../Design/evidence';
import { Freshness } from './Freshness';

/** Up to this age an observation is shown as fresh: one missed provider update at the expected hourly to two-hourly cadence. */
export const freshForMs = stalenessLimits.marketFresh;

/** Past this age an observation is shown as stale and should not drive a decision. */
export const staleAfterMs = stalenessLimits.marketStale;

export const marketEvidenceAge = (observedAt: Date | string | undefined, now: Date = new Date(), limits?: EvidenceAgeHours) => {
    const fresh = assessEvidenceAge(observedAt, 'marketFresh', limits, now);
    const stale = assessEvidenceAge(observedAt, 'marketStale', limits, now);
    const freshness = !observedAt || !Number.isFinite(new Date(observedAt).getTime()) ? Freshness.Unknown
        : stale.stale ? Freshness.Stale : fresh.stale ? Freshness.Aging : Freshness.Fresh;
    return { freshness, assessment: { olderThanDefault: fresh.olderThanDefault || stale.olderThanDefault, custom: fresh.custom || stale.custom } };
};

export const freshnessOf = (observedAt: Date | string | undefined, now?: Date, limits?: EvidenceAgeHours): Freshness =>
    marketEvidenceAge(observedAt, now, limits).freshness;

/** Compact price: `12g 34s 56c`, dropping leading zero units. Missing stays missing; it is never shown as zero. */
export const formatPrice = (copper: number | undefined | null, locale = 'en-US'): string => {
    if (copper === undefined || copper === null) return '—';
    const sign = copper < 0 ? '−' : '';
    const value = Math.abs(Math.round(copper));
    const gold = Math.floor(value / 10000);
    const silver = Math.floor((value % 10000) / 100);
    const rest = value % 100;
    if (gold > 0) return `${sign}${gold.toLocaleString(locale)}g ${silver}s ${rest}c`;
    if (silver > 0) return `${sign}${silver}s ${rest}c`;
    return `${sign}${rest}c`;
};

export const formatQuantity = (quantity: number | undefined | null, locale = 'en-US'): string =>
    quantity === undefined || quantity === null ? '—' : quantity.toLocaleString(locale);

export const formatPercent = (percent: number | undefined | null, locale = 'en-US'): string => {
    if (percent === undefined || percent === null) return '—';
    const rounded = Math.round(percent * 10) / 10;
    return `${rounded > 0 ? '+' : rounded < 0 ? '−' : ''}${new Intl.NumberFormat(locale, { minimumFractionDigits: 1, maximumFractionDigits: 1, useGrouping: false }).format(Math.abs(rounded))}%`;
};

export const formatDateTime = (value: Date | string | undefined, locale?: string, never = 'Never'): string =>
    value ? new Date(value).toLocaleString(locale, { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' }) : never;

/** Parses `12g 34s 56c`, `12g`, `34s` or a plain copper number. Returns undefined when the text is not a price. */
export const parsePrice = (text: string): number | undefined => {
    const trimmed = text.trim().toLowerCase();
    if (/^\d+$/.test(trimmed)) return Number(trimmed);
    const match = /^(?:(\d+)\s*g)?\s*(?:(\d+)\s*s)?\s*(?:(\d+)\s*c)?$/.exec(trimmed);
    if (!match || !trimmed) return undefined;
    return (Number(match[1] ?? 0) * 10000) + (Number(match[2] ?? 0) * 100) + Number(match[3] ?? 0);
};

const categoryLabels: Record<string, string> = {
    material: 'Material',
    consumable: 'Consumable',
    gear: 'Gear',
    recipe: 'Recipe',
    other: 'Other',
};

export const categoryLabel = (category: string): string => categoryLabels[category] ?? 'Other';
