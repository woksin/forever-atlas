// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { isStale } from '../../Design/format';

/** none: never imported; stale: observed more than seven days ago; fresh otherwise. Mirrors the server's seven day rule. */
export type Freshness = 'none' | 'stale' | 'fresh';

export const freshnessOf = (observedAt: Date | string | undefined | null, completeness?: SectionCompleteness, now?: Date): Freshness => {
    if (!observedAt || completeness === SectionCompleteness.unknown) return 'none';
    return isStale(observedAt, now) ? 'stale' : 'fresh';
};

/** The newest of several observation times, or undefined when none was observed. */
export const newest = (...times: (Date | string | undefined | null)[]): Date | undefined => {
    const present = times.filter((time): time is Date | string => !!time).map(time => new Date(time));
    return present.length === 0 ? undefined : new Date(Math.max(...present.map(time => time.getTime())));
};
