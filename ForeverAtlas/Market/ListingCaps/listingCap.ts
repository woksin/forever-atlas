// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Each row of the live own-auctions feed is one listing, regardless of stack size or character. */
export const countLiveListings = (rows: readonly { listing: { itemId: number } }[]): ReadonlyMap<number, number> => {
    const counts = new Map<number, number>();
    for (const { listing: { itemId } } of rows) counts.set(itemId, (counts.get(itemId) ?? 0) + 1);
    return counts;
};

/** A further post adds one listing. An unavailable feed is not evidence of zero listings. */
export const reviewListingCap = (cap: number | undefined, itemId: number, counts?: ReadonlyMap<number, number>) => {
    if (cap === undefined) return undefined;
    const live = counts && (counts.get(itemId) ?? 0);
    return { cap, live, holdBack: cap === 0 || (live !== undefined && live >= cap) };
};
