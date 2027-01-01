// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Payer and sharers are indexes in the player list. A missing list means everyone shares. */
export interface SettleUpExpense {
    payer: number;
    copper: number;
    sharers?: number[];
}
