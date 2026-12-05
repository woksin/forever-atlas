// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ShoppingExportLine } from './ShoppingExportLine';

/** A price ask older than this is not offered as a max unit price. */
export const freshAskWindowMs = 24 * 60 * 60 * 1000;

/**
 * The max unit price in copper, only when the line has a fresh auction ask observed for the scoped market.
 * Vendor, unknown and stale prices are omitted rather than guessed.
 */
export const maxUnitPriceCopper = (line: ShoppingExportLine, now: Date = new Date()): number | undefined => {
    if (line.source !== 'auction' || line.unitCopper === undefined || line.unitCopper === null || !line.observedAt) return undefined;
    const age = now.getTime() - new Date(line.observedAt).getTime();
    return Number.isFinite(age) && age >= 0 && age <= freshAskWindowMs ? line.unitCopper : undefined;
};

const exportable = (lines: readonly ShoppingExportLine[]) => lines.filter(line => line.quantity > 0);

/** One "Item name xQty" line per item. */
export const toPlainText = (lines: readonly ShoppingExportLine[]): string =>
    exportable(lines).map(line => `${line.name} x${line.quantity}`).join('\n');

// Quoting alone does not stop spreadsheet formula interpretation of item names.
const formulaStart = /^\s*[=+\-@＝＋－＠\t\r\n]/;

const csvCell = (value: string): string => {
    const safe = formulaStart.test(value) ? `'${value}` : value;
    return /[",\r\n]/.test(safe) ? `"${safe.replaceAll('"', '""')}"` : safe;
};

/** CSV with the columns itemId,name,quantity,maxUnitPrice. maxUnitPrice is in copper and empty unless a fresh ask exists. */
export const toCsv = (lines: readonly ShoppingExportLine[], now: Date = new Date()): string =>
    ['itemId,name,quantity,maxUnitPrice']
        .concat(exportable(lines).map(line => [String(line.itemId), csvCell(line.name), String(line.quantity), String(maxUnitPriceCopper(line, now) ?? '')].join(',')))
        .join('\r\n') + '\r\n';
