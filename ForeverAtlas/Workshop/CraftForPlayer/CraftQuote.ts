// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface CraftQuote {
    askingCopper: bigint;
    materialsCopper: bigint;
    /** Rounded up to whole copper, so the parts add up to the asking price. */
    timeCopper: bigint;
    extraCopper: bigint;
    offer?: {
        remainingCopper: bigint;
        belowAsking: boolean;
        hourlyCopper?: bigint;
    };
}
