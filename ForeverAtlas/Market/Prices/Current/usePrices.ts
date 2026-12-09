// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { ScreenerPrice, ScreenerPricesInWorkspace } from './Screener';

/** Live current prices of one market scope, for views that mark other data against them. Empty until the market is known. */
export const usePrices = (workspaceId: Guid | undefined, marketKey: string | undefined): ScreenerPrice[] => {
    const [result] = ScreenerPricesInWorkspace.when(!!workspaceId && !!marketKey).use(workspaceId && marketKey ? { workspaceId, marketKey } : undefined);
    return result.data;
};
