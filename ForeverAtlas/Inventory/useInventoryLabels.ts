// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { InventoryOverview } from './Holdings/Search/Search';
import { ItemBinding } from '../Accounts/Import/ItemBinding';
import { inventoryText } from './inventoryText';
import { useMessageFormat } from '../Localization/useMessageFormat';

type Row = InventoryOverview['rows'][number];

/** Localized labels and number formatting for the Inventory screens. Unknown tokens from the server are shown as sent. */
export const useInventoryLabels = () => {
    const text = useTranslation(inventoryText);
    const format = useMessageFormat();
    const qty = (value: number) => value.toLocaleString(format.locale ?? 'en-US');

    const locationLabels: Record<string, string> = { bags: text.tabs.bags, bank: text.tabs.bank, mail: text.tabs.mail, auction: text.tabs.auction, equipped: text.tabs.equipped };
    const locationLabel = (location: string) => locationLabels[location] ?? location;

    const notTransferable: Record<string, string> = { equipped: text.transferable.equipped, mail: text.transferable.mail, auction: text.transferable.auction };
    const notTransferableReason: Record<string, string> = { equipped: text.transferable.equippedReason, mail: text.transferable.mailReason, auction: text.transferable.auctionReason };
    const timeLeft: Record<string, string> = {
        short: text.timeLeft.short, medium: text.timeLeft.medium, long: text.timeLeft.long, veryLong: text.timeLeft.veryLong, ended: text.timeLeft.ended,
    };

    const listingLabel = (row: Row) => {
        if (row.location !== 'auction') return text.common.dash;
        const buyout = row.buyoutCopper === undefined || row.buyoutCopper === null
            ? text.listing.buyoutUnknown
            : format.fill(text.listing.buyout, { copper: qty(row.buyoutCopper) });
        return format.fill(text.listing.summary, { buyout, timeLeft: row.timeLeft ? timeLeft[row.timeLeft] ?? row.timeLeft : text.timeLeft.unknown });
    };

    const bindingKinds: Record<ItemBinding, string> = {
        [ItemBinding.soulbound]: text.binding.soulbound,
        [ItemBinding.bindOnEquip]: text.binding.bindOnEquip,
        [ItemBinding.bindOnUse]: text.binding.bindOnUse,
        [ItemBinding.account]: text.binding.account,
    };

    /** Binding as observed per stack. Only bag and bank stacks can carry it; anything not observed stays unknown, never unbound. */
    const boundStateLabel = (row: Row) => {
        if (row.location !== 'bags' && row.location !== 'bank') return text.common.dash;
        const bound = row.boundQuantity ?? 0;
        const unbound = row.unboundQuantity ?? 0;
        const unknown = row.quantity - bound - unbound;
        if (bound === 0 && unbound === 0) return text.binding.unknown;
        if (bound === row.quantity) return text.binding.bound;
        if (unbound === row.quantity) return text.binding.notBound;
        return [
            bound > 0 && format.fill(text.binding.partBound, { count: qty(bound) }),
            unbound > 0 && format.fill(text.binding.partNotBound, { count: qty(unbound) }),
            unknown > 0 && format.fill(text.binding.partUnknown, { count: qty(unknown) }),
        ].filter(Boolean).join(', ');
    };

    const bindingLabel = (row: Row) => {
        const bound = row.boundQuantity ?? 0;
        return [
            boundStateLabel(row),
            ...(row.bindingBreakdown?.map(entry => `${qty(entry.quantity)} × ${bindingKinds[entry.kind] ?? text.binding.unknown}`) ?? []),
            bound > 0 && format.fill(text.binding.restricted, { count: qty(bound) }),
        ].filter(Boolean).join(' · ');
    };

    return {
        text, format, qty, locationLabel, listingLabel, bindingLabel,
        transferableLabel: (row: Row) => row.isTransferable ? text.transferable.yes : notTransferable[row.location] ?? text.transferable.no,
        notTransferableReasonLabel: (row: Row) => (row.boundQuantity ?? 0) > 0
            ? text.binding.bound : notTransferableReason[row.location] ?? text.transferable.no,
    };
};
