// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ShoppingExportLine } from './ShoppingExportLine';

/** Shown wherever the generated string is offered. */
export const auctionatorFormatWarning = 'Auctionator import format unverified for Forever — check in game.';

/**
 * ASSUMED FORMAT, UNVERIFIED for WoW Forever. This is the only place that knows it, so fix it here after checking in game.
 *
 * Assumption (modelled on Auctionator's shopping list export, not confirmed): a single string of
 * "listName^term^term^...", where each term is an exact-name search written as
 * "searchString;categoryKey;minLevel;maxLevel;minItemLevel;maxItemLevel;minPrice;maxPrice;quality;;;quantity;"
 * with the name wrapped in double quotes for an exact match, unused fields left at 0 or empty,
 * and quantity in the second-to-last field. Prices are never written.
 * Separators (^ and ;) and quotes are stripped from names so a name cannot break the structure.
 */
export const toAuctionatorImportString = (lines: readonly ShoppingExportLine[], listName = 'Forever Atlas'): string => {
    const clean = (text: string) => text.replace(/[\^;"\r\n]/g, ' ').replace(/\s+/g, ' ').trim();
    const terms = lines
        .filter(line => line.quantity > 0 && clean(line.name).length > 0)
        .map(line => `"${clean(line.name)}";;0;0;0;0;0;0;0;0;;#;;${line.quantity}`);
    return [clean(listName), ...terms].join('^');
};
