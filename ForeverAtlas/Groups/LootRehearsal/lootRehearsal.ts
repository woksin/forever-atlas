// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { seededRandom } from '../repeatableShuffle.ts';

export interface SeasonSetup {
    raiders: number;
    weeks: number;
    /** Items that drop in one week's raid. */
    dropsPerWeek: number;
    /** Different items that can drop, all equally likely. */
    lootTable: number;
    /** Different items each raider wants, in order. At most the size of the loot table. */
    wishes: number;
}

export const lootRules = ['roll', 'msPlusOne', 'softReserve', 'priorityList', 'longestWait'] as const;
export type LootRule = typeof lootRules[number];

/** How a season went under one rule, as averages over the rehearsed seasons. */
export interface RuleOutcome {
    rule: LootRule;
    /** Raiders who ended the season without an item. */
    withoutItem: number;
    /** Raiders who won the item at the top of their own list. */
    gotFirstWish: number;
    /** Weeks in a row without an item, for the raider who waited longest. Someone who has everything they want is not waiting. */
    longestWait: number;
    /** Items won by the raider with the fewest and by the raider with the most. */
    fewest: number;
    most: number;
}

export const seasonsRehearsed = 100;

type Random = () => number;

const shuffle = <T>(random: Random, entries: T[]): T[] => {
    for (let index = entries.length - 1; index > 0; index--) {
        const other = Math.floor(random() * (index + 1));
        [entries[index], entries[other]] = [entries[other], entries[index]];
    }
    return entries;
};
const upTo = (count: number) => Array.from({ length: count }, (_, index) => index);

interface Season {
    /** Per raider, item numbers with the most wanted first. */
    wishes: number[][];
    /** Per week, the item numbers that dropped. */
    drops: number[][];
    /** Per item, every raider in the order a priority list would give. */
    priority: number[][];
}

const imagine = ({ raiders, weeks, dropsPerWeek, lootTable, wishes }: SeasonSetup, random: Random): Season => ({
    wishes: upTo(raiders).map(() => shuffle(random, upTo(lootTable)).slice(0, wishes)),
    drops: upTo(weeks).map(() => upTo(dropsPerWeek).map(() => Math.floor(random() * lootTable))),
    priority: upTo(lootTable).map(() => shuffle(random, upTo(raiders))),
});

/** Those with the lowest value. */
const lowest = (raiders: number[], value: (raider: number) => number): number[] => {
    const least = Math.min(...raiders.map(value));
    return raiders.filter(raider => value(raider) === least);
};

/** Plays one season and returns the items each raider won, week by week. */
const play = (season: Season, rule: LootRule, random: Random) => {
    const raiders = upTo(season.wishes.length);
    const wanted = season.wishes.map(list => new Set(list));
    const wins = raiders.map(() => 0);
    const lastWin = raiders.map(() => -1);
    const longest = raiders.map(() => 0);
    const gotFirstWish = raiders.map(() => false);

    season.drops.forEach((drops, week) => {
        const thisWeek = raiders.map(() => 0);
        // Everyone reserves the item highest on their list that they do not have yet.
        const reserved = season.wishes.map((list, raider) => list.find(item => wanted[raider].has(item)));
        /** Who the rule lets roll for the item. */
        const inTheRunning = (item: number, interested: number[]): number[] => {
            switch (rule) {
                case 'msPlusOne': return lowest(interested, raider => thisWeek[raider]);
                case 'softReserve': {
                    const reservers = interested.filter(raider => reserved[raider] === item);
                    return reservers.length > 0 ? reservers : interested;
                }
                case 'priorityList': return lowest(interested, raider => season.priority[item].indexOf(raider));
                case 'longestWait': return lowest(interested, raider => lastWin[raider]);
                default: return interested;
            }
        };
        for (const item of drops) {
            const interested = raiders.filter(raider => wanted[raider].has(item));
            if (interested.length === 0) continue;
            const running = inTheRunning(item, interested);
            const winner = running[Math.floor(random() * running.length)];
            wanted[winner].delete(item);
            wins[winner]++;
            thisWeek[winner]++;
            longest[winner] = Math.max(longest[winner], week - lastWin[winner] - 1);
            lastWin[winner] = week;
            if (season.wishes[winner][0] === item) gotFirstWish[winner] = true;
        }
    });
    return { wins, gotFirstWish, longestWait: Math.max(...raiders.map(raider => Math.max(longest[raider], wanted[raider].size > 0 ? season.drops.length - 1 - lastWin[raider] : 0))) };
};

/**
 * Plays the same imagined seasons once under each rule, so a difference comes from the rule and the rolls, not from other drops.
 * The same seed always gives the same answer.
 */
export const rehearse = (setup: SeasonSetup, seed: number, seasons = seasonsRehearsed): RuleOutcome[] => {
    const outcomes = lootRules.map((rule): RuleOutcome => ({ rule, withoutItem: 0, gotFirstWish: 0, longestWait: 0, fewest: 0, most: 0 }));
    for (let index = 0; index < seasons; index++) {
        const season = imagine(setup, seededRandom(seed * 1_000_003 + index));
        for (const outcome of outcomes) {
            const { wins, gotFirstWish, longestWait } = play(season, outcome.rule, seededRandom(seed * 1_000_003 + index + 500_000));
            outcome.withoutItem += wins.filter(count => count === 0).length / seasons;
            outcome.gotFirstWish += gotFirstWish.filter(Boolean).length / seasons;
            outcome.longestWait += longestWait / seasons;
            outcome.fewest += Math.min(...wins) / seasons;
            outcome.most += Math.max(...wins) / seasons;
        }
    }
    return outcomes;
};
