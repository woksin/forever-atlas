// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface TimedPrice {
    day: number;
    hour: number;
    priceIndex?: number | null;
}

/** Differences smaller than this are shown as no difference. */
const smallestDifference = 0.0005;

/** The weekday and hour with the lowest price index, or nothing when none was below the median. The earliest wins a tie. */
export const cheapestTime = (cells: readonly TimedPrice[]) => cells.reduce<{ day: number; hour: number; priceIndex: number } | undefined>(
    (lowest, { day, hour, priceIndex }) => priceIndex != null && priceIndex <= 1 - smallestDifference && priceIndex < (lowest?.priceIndex ?? 1)
        ? { day, hour, priceIndex } : lowest,
    undefined);
