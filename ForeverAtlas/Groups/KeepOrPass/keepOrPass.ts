// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { attemptsForChance, huntersWhoSawIt } from '../../Farming/DropAttempts/Tracking/hundredHunters.ts';

export interface NextTime {
    /** The player's own estimate per run, above 0 and at most 1. */
    dropChance: number;
    runsPerWeek: number;
    /** Other people who would want the item when it drops again. */
    others: number;
}

export const weeksAhead = [4, 8, 12] as const;

/** The chance to win the item in one run, when everyone who wants it has the same chance. */
const chancePerRun = ({ dropChance, others }: NextTime) => dropChance / (others + 1);

/** How many of 100 imagined players in the same situation would have won the item by then. */
export const winnersOutOf100 = (next: NextTime, weeks: number): number =>
    huntersWhoSawIt(-Math.expm1(next.runsPerWeek * weeks * Math.log1p(-chancePerRun(next))));

/** Whole weeks until the chance is at least one in two; undefined when it is further away than anyone can plan for. */
export const weeksToEvenChance = (next: NextTime): number | undefined => {
    const runs = attemptsForChance(chancePerRun(next), 0.5);
    return runs === undefined ? undefined : Math.ceil(runs / next.runsPerWeek);
};

/** Reads a whole number in a range; undefined when the text is anything else. */
export const parseWhole = (text: string, least: number, most: number): number | undefined => {
    const trimmed = text.trim();
    if (!/^\d{1,4}$/.test(trimmed)) return undefined;
    const value = Number(trimmed);
    return value >= least && value <= most ? value : undefined;
};

export interface SharedTarget { itemId: number; rank?: number; wearingId?: number }

const itemId = (value: string | null) => parseId(value, 2_147_483_647);
const parseId = (value: string | null, most: number) =>
    value && /^[1-9]\d{0,9}$/.test(value) && Number(value) <= most ? Number(value) : undefined;

/** Reads the target a link from the gear page carries. Only numbers, so a link cannot put words on the page. */
export const readTarget = (params: URLSearchParams): SharedTarget | undefined => {
    const item = itemId(params.get('item'));
    return item === undefined ? undefined : { itemId: item, rank: parseId(params.get('rank'), 99), wearingId: itemId(params.get('wearing')) };
};

export const keepOrPassPath = ({ itemId, rank, wearingId }: SharedTarget): string => {
    const params = new URLSearchParams({ item: String(itemId) });
    if (rank !== undefined) params.set('rank', String(rank));
    if (wearingId !== undefined) params.set('wearing', String(wearingId));
    return `/groups/keep-or-pass?${params}`;
};
