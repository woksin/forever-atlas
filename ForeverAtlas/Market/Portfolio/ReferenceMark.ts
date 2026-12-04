// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** A reference price a holding can be marked against, with what is needed to judge it. */
export interface ReferenceMark {
    itemId: number;
    itemName: string;
    referenceCopper?: number;
    observedAt?: Date;
    isFixture: boolean;
}
