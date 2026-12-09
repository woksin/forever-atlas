// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FarmCostCategory } from '../FarmCostCategory';
import { FarmSaleChannel } from '../FarmSaleChannel';
import { FarmCashKind } from '../FarmCashKind';
import { LootValueBasis } from '../LootValueBasis';
import type { FarmingText } from '../../farmingText';

type Labels = FarmingText['labels'];

export const costCategoryLabels = (text: Labels): Record<FarmCostCategory, string> => ({
    [FarmCostCategory.repairs]: text.costCategory.repairs,
    [FarmCostCategory.consumables]: text.costCategory.consumables,
    [FarmCostCategory.ammo]: text.costCategory.ammo,
    [FarmCostCategory.travel]: text.costCategory.travel,
    [FarmCostCategory.deposits]: text.costCategory.deposits,
    [FarmCostCategory.other]: text.costCategory.other,
});

export const saleChannelLabels = (text: Labels): Record<FarmSaleChannel, string> => ({
    [FarmSaleChannel.vendor]: text.saleChannel.vendor,
    [FarmSaleChannel.auction]: text.saleChannel.auction,
    [FarmSaleChannel.trade]: text.saleChannel.trade,
});

export const cashKindLabels = (text: Labels): Record<FarmCashKind, string> => ({
    [FarmCashKind.rawGold]: text.cashKind.rawGold,
    [FarmCashKind.sale]: text.cashKind.sale,
    [FarmCashKind.cost]: text.cashKind.cost,
});

export const valueBasisLabels = (text: Labels): Record<LootValueBasis, string> => ({
    [LootValueBasis.unknown]: text.valueBasis.unknown,
    [LootValueBasis.referenceEstimate]: text.valueBasis.referenceEstimate,
    [LootValueBasis.vendorPrice]: text.valueBasis.vendorPrice,
});
