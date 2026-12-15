// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { clearAlternatives } from '../../../Design/clearAlternatives.ts';

interface Ranked {
    key: string;
    gold?: { midCopper: number } | null;
    rank: number;
    eligibility: string;
    supersededByKey?: string | null;
}

interface Strip {
    hasMarketData: boolean;
    marketIsFixture: boolean;
    marketDataAt?: Date | string;
}

/** How many ranked alternatives sit under the headline. */
export const alternativeCount = 4;

/** The headline is the action the player chose among the alternatives, otherwise the top-ranked one the advice names. */
export const chooseHeadline = <T extends Ranked>(activities: readonly T[], heroKey: string | undefined, chosenKey: string | undefined): T | undefined =>
    activities.find(activity => activity.key === chosenKey) ?? activities.find(activity => activity.key === heroKey);

/**
 * The next ranked actions that can be done or verified and that clearly beat the headline's expected gold; blocked and
 * superseded rows, rows without a known value and rows within the minimum gain stay in the full list only. Empty when the
 * headline has no known value, because no gain can then be stated.
 */
export const headlineAlternatives = <T extends Ranked>(activities: readonly T[], headline: T): T[] =>
    clearAlternatives(
        headline.gold?.midCopper,
        activities
            .filter(activity => activity.key !== headline.key && activity.eligibility !== 'blocked' && !activity.supersededByKey)
            .map(activity => ({ activity, value: activity.gold?.midCopper }))
            .sort((left, right) => left.activity.rank - right.activity.rank))
        .map(candidate => candidate.activity)
        .slice(0, alternativeCount);

export type HeadlineBasis =
    | { kind: 'example' }
    | { kind: 'scan'; at: Date | string }
    | { kind: 'noScan' };

/** What the headline value was calculated from, taken from what the advice already reports about its prices. */
export const headlineBasis = (strip: Strip, isDemo: boolean): HeadlineBasis =>
    isDemo || (strip.hasMarketData && strip.marketIsFixture) ? { kind: 'example' }
        : strip.hasMarketData && strip.marketDataAt ? { kind: 'scan', at: strip.marketDataAt }
            : { kind: 'noScan' };
