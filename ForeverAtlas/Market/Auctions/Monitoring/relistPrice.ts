// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { freshForMs } from '../../marketFormat';
import { AuctionComparison } from './AuctionComparison';
import { OwnAuction } from './Monitoring';

export const defaultCopperStep = 1;

export const copperStepOf = (value: string): number | undefined => {
    if (!/^\d+$/.test(value)) return undefined;
    const copper = Number(value);
    return copper > 0 && Number.isSafeInteger(copper) ? copper : undefined;
};

const isRecent = (observedAt: Date | undefined, now: number) => {
    const age = now - (observedAt?.getTime() ?? NaN);
    return age >= 0 && age <= freshForMs;
};

/** Downgrade cached comparisons as the observations age; only the query can mark them comparable. */
export const comparisonAt = (row: OwnAuction, now = Date.now()): AuctionComparison => {
    const { comparison } = row;
    if (comparison !== AuctionComparison.undercut && comparison !== AuctionComparison.notUndercut) return comparison;
    if (!isRecent(row.ask?.observedAt, now)) return AuctionComparison.askNotRecent;
    if (!isRecent(row.listing.observedAt, now)) return AuctionComparison.listingNotRecent;
    return comparison;
};

const canRelist = (row: OwnAuction, now: number) => !row.listing.isDemo &&
    (row.listing.expiresAt?.getTime() ?? Infinity) > now && comparisonAt(row, now) === AuctionComparison.undercut;

/** Suggestions only for undercut real listings; a 1 copper ask cannot be underbid. */
export const relistUnitCopper = (row: OwnAuction, step: number | undefined, now = Date.now()): number | undefined => {
    if (step === undefined || !canRelist(row, now)) return undefined;

    const ask = row.ask?.unitCopper;
    if (ask == null || ask <= 1) return undefined;
    if (!Number.isSafeInteger(ask) || !Number.isSafeInteger(row.listing.stackBuyoutCopper)) return undefined;
    return Math.max(1, ask - step);
};
