// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { isItemIdLabel } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import type { ShoppingExportLine } from './ShoppingExportLine';

/** Source: Auctionator 357, Shopping/ImportExport.lua and Search/Advanced.lua. Not part of the import string. */
export const auctionatorFormatVersion = '357';

export class AuctionatorShoppingFormatter {
    static format(lines: readonly ShoppingExportLine[], listName: string) {
        const entries = lines.flatMap(({ itemId, name, quantity }) => {
            const search = name.trim();
            if (isItemIdLabel(itemId, search) || /[;^"\r\n]/.test(search) || !Number.isSafeInteger(quantity) || quantity <= 0) return [];

            // Exact name, category, item level (2), level (2), crafted level (2), price (2), quality, tier, expansion, quantity.
            return [[`"${search}"`, ...Array<string>(12).fill(''), quantity].join(';')];
        });
        return {
            value: entries.length ? [listName, ...entries].join('^') : '',
            omitted: lines.length - entries.length,
        };
    }
}
