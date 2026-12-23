// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { assessEvidenceAge, stalenessLimits, type EvidenceAgeHours } from '../Design/evidence';
import { Freshness } from './Freshness';

export { formatPrice, parsePrice } from './marketPrice.ts';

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

export const formatQuantity = (quantity: number | undefined | null, locale = 'en-US'): string =>
    quantity === undefined || quantity === null ? '—' : quantity.toLocaleString(locale);

export const formatPercent = (percent: number | undefined | null, locale = 'en-US'): string => {
    if (percent === undefined || percent === null) return '—';
    const rounded = Math.round(percent * 10) / 10;
    return `${rounded > 0 ? '+' : rounded < 0 ? '−' : ''}${new Intl.NumberFormat(locale, { minimumFractionDigits: 1, maximumFractionDigits: 1, useGrouping: false }).format(Math.abs(rounded))}%`;
};

export const formatDateTime = (value: Date | string | undefined, locale: string | undefined, never = 'Never'): string =>
    value ? new Date(value).toLocaleString(locale, { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' }) : never;

const categoryLabels: Record<string, string> = {
    material: 'Material',
    consumable: 'Consumable',
    gear: 'Gear',
    recipe: 'Recipe',
    other: 'Other',
};

export const categoryLabel = (category: string): string => categoryLabels[category] ?? 'Other';
