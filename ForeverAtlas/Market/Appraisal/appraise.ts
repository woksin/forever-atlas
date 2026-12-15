// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const maxAppraisalLines = 500;
const maxLineLength = 300;
const maxQuantity = 1_000_000;

export interface AppraisalCatalog {
    /** Lower-cased exact item name to item id. Names shared by several items must be left out. */
    idByName: ReadonlyMap<string, number>;
    nameById: ReadonlyMap<number, string>;
    /** Current observed ask in copper per item id; a missing or null entry means no observed ask. */
    askById: ReadonlyMap<number, number | null | undefined>;
}

export interface AppraisalRow {
    itemId: number;
    name: string;
    quantity: number;
    unitCopper?: number;
    valueCopper?: number;
}

export interface Appraisal {
    rows: AppraisalRow[];
    unmatched: string[];
    /** Sum of the rows that have an observed ask only. */
    totalCopper: number;
    withoutValue: number;
    /** Lines past the cap that were not read. */
    skippedLines: number;
}

const itemLink = /(?:\|c[0-9a-f]{8})?\|Hitem:(\d+)(?::-?\d*)*\|h\[([^|\]]*)\]\|h(?:\|r)?/gi;
const clampQuantity = (value: string) => Math.min(Math.max(Number.parseInt(value, 10) || 1, 1), maxQuantity);

/** Splits "20x Runecloth", "Runecloth x20", "Runecloth 20" or "Runecloth<TAB>20" into name and quantity. */
const withQuantity = (text: string, resolves: (name: string) => boolean): { name: string; quantity: number } => {
    const whole = text.trim().replace(/^\[(.*)\]$/, '$1').trim();
    if (resolves(whole)) return { name: whole, quantity: 1 };
    const patterns = [/^(\d+)\s*[x×]\s*(.+)$/i, /^(.+?)\s*[x×]\s*(\d+)$/i, /^(.+?)\s+(\d+)$/];
    for (const [index, pattern] of patterns.entries()) {
        const match = whole.match(pattern);
        if (!match) continue;
        const [name, count] = index === 0 ? [match[2], match[1]] : [match[1], match[2]];
        return { name: name.trim().replace(/^\[(.*)\]$/, '$1').trim(), quantity: clampQuantity(count) };
    }
    return { name: whole, quantity: 1 };
};

/** Reads a pasted list and values it from observed asks. Pure; the input is capped so a huge paste cannot stall the page. */
export const appraise = (text: string, catalog: AppraisalCatalog): Appraisal => {
    const lines = text.split(/\r?\n/);
    const merged = new Map<number, AppraisalRow>();
    const unmatched: string[] = [];
    const add = (itemId: number, name: string, quantity: number) => {
        const known = catalog.nameById.get(itemId) ?? name;
        const existing = merged.get(itemId);
        if (existing) existing.quantity = Math.min(existing.quantity + quantity, maxQuantity);
        else merged.set(itemId, { itemId, name: known, quantity });
    };
    const resolves = (name: string) => catalog.idByName.has(name.toLowerCase());

    for (const raw of lines.slice(0, maxAppraisalLines)) {
        const line = raw.trim();
        if (!line) continue;
        if (line.length > maxLineLength) { unmatched.push(`${line.slice(0, maxLineLength)}…`); continue; }

        const links = [...line.matchAll(itemLink)];
        if (links.length > 0) {
            const rest = line.replace(itemLink, ' ');
            const count = rest.match(/(?:^|\s)(?:(\d+)\s*[x×]|[x×]\s*(\d+))(?:\s|$)|\s(\d+)\s*$/i);
            const quantity = links.length === 1 && count ? clampQuantity(count[1] ?? count[2] ?? count[3]) : 1;
            for (const link of links) add(Number(link[1]), link[2], quantity);
            continue;
        }

        const { name, quantity } = withQuantity(line, resolves);
        const itemId = catalog.idByName.get(name.toLowerCase());
        if (itemId == null) unmatched.push(line);
        else add(itemId, name, quantity);
    }

    const rows = [...merged.values()];
    for (const row of rows) {
        const ask = catalog.askById.get(row.itemId);
        if (ask != null) { row.unitCopper = ask; row.valueCopper = ask * row.quantity; }
    }
    return {
        rows,
        unmatched,
        totalCopper: rows.reduce((sum, row) => sum + (row.valueCopper ?? 0), 0),
        withoutValue: rows.filter(row => row.valueCopper == null).length,
        skippedLines: Math.max(lines.length - maxAppraisalLines, 0),
    };
};
