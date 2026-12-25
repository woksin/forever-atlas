// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { assessEvidenceAge, type EvidenceAgeHours } from '../../Design/evidence.ts';

export const roundsPerGame = 10;
export const minimumItems = 20;

/** The scan files the player imported from their own client. Mirrors Market/Deals/OwnScanSources.cs; change both together. */
const ownScanProviders: ReadonlySet<string> = new Set(['auctionator-scan', 'ahdb-scan', 'auctioneer-classic-era-scan']);

export interface ScannedPrice {
    itemId: number;
    itemName: string;
    askCopper?: number | null;
    observedAt: Date | string;
    providerId: string;
    factType: string;
    isFixture: boolean;
}

export interface GameItem {
    itemId: number;
    name: string;
    copper: number;
    observedAt: Date | string;
    factType: string;
}

export type Round = readonly [GameItem, GameItem];

/**
 * An inferred time is the file time, the latest the scan can have happened, so how old that price is stays unknown.
 * Market/Deals/Finding/ScanQuote.cs treats it as stale for the same reason.
 */
const isCurrent = ({ observedAt, factType }: ScannedPrice, limits: EvidenceAgeHours | undefined, now: Date) => {
    const at = new Date(observedAt).getTime();
    return factType !== 'inferred' && factType !== 'fixture' && at > 0 && at <= now.getTime()
        && !assessEvidenceAge(observedAt, 'marketStale', limits, now).stale;
};

/** The player's own, current, priced and named items. */
export const usableItems = (prices: readonly ScannedPrice[], nameOf: (price: ScannedPrice) => string | undefined,
    limits?: EvidenceAgeHours, now: Date = new Date()): GameItem[] => prices.flatMap(price => {
    const { itemId, askCopper: copper, observedAt, factType } = price;
    if (price.isFixture || !ownScanProviders.has(price.providerId) || !copper || copper < 0 || !isCurrent(price, limits, now)) return [];
    const name = nameOf(price);
    return name ? [{ itemId, name, copper, observedAt, factType }] : [];
});

/** More than 10 % apart, measured against the higher price. Whole copper keeps the boundary exact. */
export const differsEnough = (first: number, second: number) => Math.abs(first - second) * 10 > Math.max(first, second);

// Mulberry32: small, repeatable and good enough to shuffle a game.
const seededRandom = (seed: number) => {
    let state = seed >>> 0;
    return () => {
        state = (state + 0x6D2B79F5) >>> 0;
        let value = Math.imul(state ^ (state >>> 15), state | 1);
        value ^= value + Math.imul(value ^ (value >>> 7), value | 61);
        return ((value ^ (value >>> 14)) >>> 0) / 4294967296;
    };
};

const shuffle = <T>(values: T[], random: () => number) => {
    for (let index = values.length - 1; index > 0; index--) {
        const other = Math.floor(random() * (index + 1));
        [values[index], values[other]] = [values[other], values[index]];
    }
    return values;
};

const pairKey = (first: GameItem, second: GameItem) =>
    `${Math.min(first.itemId, second.itemId)}:${Math.max(first.itemId, second.itemId)}`;

const findPair = (items: readonly GameItem[], played: ReadonlySet<string>): Round | undefined => {
    const lowest = items.reduce((low, item) => Math.min(low, item.copper), Infinity);
    const highest = items.reduce((high, item) => Math.max(high, item.copper), 0);
    for (const first of items) {
        // Skips the inner search for an item no other price is far enough from.
        if (!differsEnough(first.copper, lowest) && !differsEnough(first.copper, highest)) continue;
        const second = items.find(item => differsEnough(first.copper, item.copper) && !played.has(pairKey(first, item)));
        if (second) return [first, second];
    }
    return undefined;
};

/**
 * Ten rounds from a seed, or undefined when there are too few items or too few pairs.
 * No pair repeats, and items that have not been in the game are used first.
 */
export const buildGame = (items: readonly GameItem[], seed: number): Round[] | undefined => {
    if (items.length < minimumItems) return undefined;
    const random = seededRandom(seed);
    const order = shuffle([...items].sort((a, b) => a.itemId - b.itemId), random);
    const uses = new Map<number, number>();
    const usesOf = (item: GameItem) => uses.get(item.itemId) ?? 0;
    const played = new Set<string>();
    const rounds: Round[] = [];
    while (rounds.length < roundsPerGame) {
        const unused = order.filter(item => !usesOf(item));
        const pair = findPair(unused, played) ?? findPair([...order].sort((a, b) => usesOf(a) - usesOf(b)), played);
        if (!pair) return undefined;
        played.add(pairKey(...pair));
        pair.forEach(item => uses.set(item.itemId, usesOf(item) + 1));
        rounds.push(random() < 0.5 ? pair : [pair[1], pair[0]]);
    }
    return rounds;
};
