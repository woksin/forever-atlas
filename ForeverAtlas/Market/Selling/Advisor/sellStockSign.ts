// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { StockPosition } from '../../../Inventory/Stock/Claims/Claims';

type StockEvidence = Pick<StockPosition, 'observedDeficit' | 'freshDeficit' | 'isEstimate' | 'hasClaims'>;

export const sellStockSign = (position?: StockEvidence | null) => {
    if (!position) return undefined;
    if ((position.observedDeficit ?? 0) > 0 || (position.isEstimate && (position.freshDeficit ?? 0) > 0)) return 'stockShortfall';
    return position.hasClaims ? 'hasClaims' : undefined;
};
