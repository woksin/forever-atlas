// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FarmCostCategory } from '../FarmCostCategory';
import { FarmSaleChannel } from '../FarmSaleChannel';
import { FarmCashKind } from '../FarmCashKind';
import { LootValueBasis } from '../LootValueBasis';

export const costCategoryLabels: Record<FarmCostCategory, string> = {
    [FarmCostCategory.repairs]: 'Repairs',
    [FarmCostCategory.consumables]: 'Consumables',
    [FarmCostCategory.ammo]: 'Ammo',
    [FarmCostCategory.travel]: 'Travel',
    [FarmCostCategory.deposits]: 'Deposits',
    [FarmCostCategory.other]: 'Other',
};

export const saleChannelLabels: Record<FarmSaleChannel, string> = {
    [FarmSaleChannel.vendor]: 'Vendor',
    [FarmSaleChannel.auction]: 'Auction',
    [FarmSaleChannel.trade]: 'Trade',
};

export const cashKindLabels: Record<FarmCashKind, string> = {
    [FarmCashKind.rawGold]: 'Raw gold',
    [FarmCashKind.sale]: 'Sale',
    [FarmCashKind.cost]: 'Cost',
};

export const valueBasisLabels: Record<LootValueBasis, string> = {
    [LootValueBasis.unknown]: 'No price',
    [LootValueBasis.referenceEstimate]: 'Reference estimate',
    [LootValueBasis.vendorPrice]: 'Vendor price',
};
