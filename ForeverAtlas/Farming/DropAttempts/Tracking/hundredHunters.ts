// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Whole hunters out of 100. Never all or none while the chance is only close to it. */
export const huntersWhoSawIt = (chanceSeenByNow: number): number => {
    if (chanceSeenByNow <= 0) return 0;
    if (chanceSeenByNow >= 1) return 100;
    return Math.min(99, Math.max(1, Math.round(chanceSeenByNow * 100)));
};

const mostAttempts = 1_000_000;

/** The fewest attempts that give at least this chance of one drop; undefined past a million. */
export const attemptsForChance = (perAttempt: number, wanted: number): number | undefined => {
    if (perAttempt >= wanted) return 1;
    // The small slack keeps an exact answer, such as 2 attempts at 50% for 75%, from being rounded up.
    const attempts = Math.ceil(Math.log1p(-wanted) / Math.log1p(-perAttempt) - 1e-9);
    return attempts > mostAttempts ? undefined : attempts;
};
