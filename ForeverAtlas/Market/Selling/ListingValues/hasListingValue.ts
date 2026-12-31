// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Whether any row has an estimated value, which is what makes the value column and its sort worth showing. */
export const hasListingValue = (rows: readonly { sellThroughValue?: { expectedCopper?: number | null } | null }[]): boolean =>
    rows.some(row => row.sellThroughValue?.expectedCopper != null);
