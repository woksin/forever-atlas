// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SectionCompleteness } from '../Accounts/Import/SectionCompleteness';

/** Presentation only: formats a copper amount as gold/silver/copper. Summation happens server-side. */
export const formatCopper = (copper: number): string => {
    const gold = Math.floor(copper / 10000);
    const silver = Math.floor((copper % 10000) / 100);
    const rest = copper % 100;
    return `${gold.toLocaleString('en-US')}g ${silver}s ${rest}c`;
};

const units: [number, string][] = [[86400, 'd'], [3600, 'h'], [60, 'm']];

/** Relative time such as "3d ago"; "just now" below a minute. */
export const formatRelative = (value: Date | string | undefined, now: Date = new Date()): string => {
    if (!value) return 'Never';
    const seconds = Math.max(0, Math.floor((now.getTime() - new Date(value).getTime()) / 1000));
    const unit = units.find(([size]) => seconds >= size);
    return unit ? `${Math.floor(seconds / unit[0])}${unit[1]} ago` : 'just now';
};

/** Mirrors the server's seven day rule for the Stale chip; the Today count itself is computed server-side. */
export const isStale = (observedAt: Date | string, now: Date = new Date()): boolean =>
    now.getTime() - new Date(observedAt).getTime() > 7 * 86400 * 1000;

export const completenessLabel = (completeness: SectionCompleteness | undefined): string => {
    switch (completeness) {
        case SectionCompleteness.complete: return 'Complete';
        case SectionCompleteness.partial: return 'Partial';
        default: return 'Unknown';
    }
};
