// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Ranked {
    key: string;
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

/** The next ranked actions that can be done or verified; blocked and superseded rows stay in the full list only. */
export const headlineAlternatives = <T extends Ranked>(activities: readonly T[], headlineKey: string): T[] =>
    activities
        .filter(activity => activity.key !== headlineKey && activity.eligibility !== 'blocked' && !activity.supersededByKey)
        .sort((left, right) => left.rank - right.rank)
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
