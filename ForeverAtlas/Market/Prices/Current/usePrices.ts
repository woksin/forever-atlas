// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ItemPrice, PricesInMarket } from './Current';

/** Live current prices of one market scope, for views that mark other data against them. Empty until the market is known. */
export const usePrices = (marketKey: string | undefined): ItemPrice[] => {
    const [result] = PricesInMarket.when(!!marketKey).use(marketKey ? { marketKey } : undefined);
    return result.data;
};
