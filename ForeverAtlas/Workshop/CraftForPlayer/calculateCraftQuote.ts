// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CraftQuote } from './CraftQuote.ts';

export const unitsPerMinute = 1_000_000_000;
export const unitsPerHour = 60n * BigInt(unitsPerMinute);
export const maxCopper = BigInt(Number.MAX_SAFE_INTEGER);

const roundedHourlyCopper = (remainingCopper: bigint, time: bigint): bigint => {
    const magnitude = remainingCopper < 0n ? -remainingCopper : remainingCopper;
    const rounded = (magnitude * unitsPerHour + time / 2n) / time;
    return remainingCopper < 0n ? -rounded : rounded;
};

/** All inputs are already checked. Keep time exact until rounding its cost up to whole copper. */
export const calculateCraftQuote = (materialsCopper: bigint, time: bigint, hourly: bigint, extraCopper: bigint, offerCopper?: bigint): CraftQuote => {
    const timeCopper = (time * hourly + unitsPerHour - 1n) / unitsPerHour;
    const askingCopper = materialsCopper + timeCopper + extraCopper;
    if (offerCopper === undefined) return { askingCopper, materialsCopper, timeCopper, extraCopper };

    const remainingCopper = offerCopper - materialsCopper;
    return {
        askingCopper, materialsCopper, timeCopper, extraCopper,
        offer: {
            remainingCopper,
            belowAsking: remainingCopper >= 0n && offerCopper < askingCopper,
            hourlyCopper: time > 0n ? roundedHourlyCopper(remainingCopper, time) : undefined,
        },
    };
};
