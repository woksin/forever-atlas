// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { LedgerCategory } from './LedgerCategory';
import { LedgerLineStatus } from './LedgerLineStatus';
import { LedgerOrigin } from './LedgerOrigin';
import { ledgerText } from './ledgerText';

/** Localized labels for the ledger enums. */
export const useLedgerLabels = () => {
    const { categories, origins, statuses } = useTranslation(ledgerText);
    const categoryLabels: Record<LedgerCategory, string> = {
        [LedgerCategory.other]: categories.other,
        [LedgerCategory.rawGold]: categories.rawGold,
        [LedgerCategory.vendorSale]: categories.vendorSale,
        [LedgerCategory.auctionSale]: categories.auctionSale,
        [LedgerCategory.trade]: categories.trade,
        [LedgerCategory.questReward]: categories.questReward,
        [LedgerCategory.repairs]: categories.repairs,
        [LedgerCategory.consumables]: categories.consumables,
        [LedgerCategory.training]: categories.training,
        [LedgerCategory.purchase]: categories.purchase,
        [LedgerCategory.auctionFees]: categories.auctionFees,
        [LedgerCategory.travel]: categories.travel,
        [LedgerCategory.mail]: categories.mail,
        [LedgerCategory.ammo]: categories.ammo,
        [LedgerCategory.deposits]: categories.deposits,
        [LedgerCategory.groupSplitPayout]: categories.groupSplitPayout,
        [LedgerCategory.gdkp]: categories.gdkp,
    };
    const originLabels: Record<LedgerOrigin, string> = {
        [LedgerOrigin.manualEntry]: origins.manualEntry,
        [LedgerOrigin.farmSession]: origins.farmSession,
        [LedgerOrigin.marketTrade]: origins.marketTrade,
        [LedgerOrigin.auctionMail]: origins.auctionMail,
        [LedgerOrigin.journalator]: origins.journalator,
        [LedgerOrigin.groupSplit]: origins.groupSplit,
        [LedgerOrigin.gdkp]: origins.gdkp,
        [LedgerOrigin.ownMailTransfer]: origins.ownMailTransfer,
    };
    const statusLabels: Record<LedgerLineStatus, string> = {
        [LedgerLineStatus.counted]: statuses.counted,
        [LedgerLineStatus.linkedDuplicate]: statuses.linkedDuplicate,
        [LedgerLineStatus.internalTransfer]: statuses.internalTransfer,
        [LedgerLineStatus.pending]: statuses.pending,
    };
    return { categoryLabels, originLabels, statusLabels };
};
