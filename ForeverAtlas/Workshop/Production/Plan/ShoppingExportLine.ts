// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The part of a production plan shopping line that an export needs. Never carries character names. */
export interface ShoppingExportLine {
    itemId: number;
    name: string;
    quantity: number;
    /** Unit price in copper, when one is known. */
    unitCopper?: number | null;
    source?: string;
    observedAt?: Date | string | null;
}
