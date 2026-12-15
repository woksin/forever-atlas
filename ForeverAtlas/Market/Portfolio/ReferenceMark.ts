// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** A reference price a holding can be marked against, with what is needed to judge it. */
import type { HistoryDepth } from '../../Economy/Pricing/PriceHistoryLabel';

export interface ReferenceMark {
    itemId: number;
    itemName: string;
    referenceCopper?: number;
    historyDepth?: HistoryDepth;
    observedAt?: Date;
    isFixture: boolean;
    /** The current ask in the latest scan; absent when the item was missing from it. */
    askCopper?: number | null;
    latestAsk?: { copper: number; observedAt: Date } | null;
}
