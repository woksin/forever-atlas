// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** What the price screens need to know about a watched item. */
export interface WatchedItem {
    itemId: number;
    alertBelowCopper?: number;
    alertAboveCopper?: number;
}
