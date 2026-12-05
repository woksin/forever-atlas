// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { LedgerCategory } from './LedgerCategory';
import { LedgerLineStatus } from './LedgerLineStatus';
import { LedgerOrigin } from './LedgerOrigin';

export const categoryLabels: Record<LedgerCategory, string> = {
    [LedgerCategory.other]: 'Other',
    [LedgerCategory.rawGold]: 'Raw gold',
    [LedgerCategory.vendorSale]: 'Vendor sale',
    [LedgerCategory.auctionSale]: 'Auction sale',
    [LedgerCategory.trade]: 'Trade',
    [LedgerCategory.questReward]: 'Quest reward',
    [LedgerCategory.repairs]: 'Repairs',
    [LedgerCategory.consumables]: 'Consumables',
    [LedgerCategory.training]: 'Training',
    [LedgerCategory.purchase]: 'Purchase',
    [LedgerCategory.auctionFees]: 'Auction fees',
    [LedgerCategory.travel]: 'Travel',
    [LedgerCategory.mail]: 'Mail',
    [LedgerCategory.ammo]: 'Ammo',
    [LedgerCategory.deposits]: 'Deposits',
};

export const originLabels: Record<LedgerOrigin, string> = {
    [LedgerOrigin.manualEntry]: 'Manual entry',
    [LedgerOrigin.farmSession]: 'Farm session',
    [LedgerOrigin.marketTrade]: 'Market trade',
    [LedgerOrigin.auctionMail]: 'Auction mail',
    [LedgerOrigin.journalator]: 'Journalator',
};

export const statusLabels: Record<LedgerLineStatus, string> = {
    [LedgerLineStatus.counted]: 'Counted',
    [LedgerLineStatus.linkedDuplicate]: 'Duplicate, not counted',
    [LedgerLineStatus.internalTransfer]: 'Internal transfer, not counted',
    [LedgerLineStatus.pending]: 'Pending, not counted',
};
