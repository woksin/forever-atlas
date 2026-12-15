// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { csvCell } from '../../Exporting/csvCell.ts';

const identity = ['character', 'characterId'] as const;
const evidence = ['source', 'observedAt', 'ageInDays'] as const;

export const holdingsColumns = {
    roster: [...identity, 'region', 'ruleset', 'class', 'race', 'level', 'faction', ...evidence],
    items: [...identity, 'location', 'itemId', 'itemName', 'quantity', ...evidence],
    currencies: [...identity, 'currencyId', 'currencyName', 'quantity', 'unit', 'maximum', ...evidence],
    professions: [...identity, 'profession', 'skill', 'maxSkill', ...evidence],
    reputation: [...identity, 'factionId', 'factionName', 'standing', 'value', 'maximum', ...evidence],
} as const;

export type HoldingsDataset = keyof typeof holdingsColumns;
export type HoldingsColumn = (typeof holdingsColumns)[HoldingsDataset][number];
export type HoldingsRow = Partial<Record<Exclude<HoldingsColumn, 'observedAt' | 'ageInDays'>, string | number | null>> & {
    observedAt?: Date | null;
};

const unobserved = 'unobserved';
const dayInMilliseconds = 86_400_000;

const observationFor = (date: Date | null | undefined, column: 'observedAt' | 'ageInDays', now: Date) => {
    if (!date || !Number.isFinite(date.getTime())) return unobserved;
    if (column === 'observedAt') return date.toISOString();
    return Math.max(0, Math.floor((now.getTime() - date.getTime()) / dayInMilliseconds));
};

const valueFor = (row: HoldingsRow, column: HoldingsColumn, now: Date): string | number => {
    if (column === 'observedAt' || column === 'ageInDays') return observationFor(row.observedAt, column, now);
    const value = row[column];
    if (typeof value === 'number') return Number.isFinite(value) ? value : unobserved;
    return value?.trim() ? value : unobserved;
};

/** Formats a single dataset without reading the clock, locale, or browser. */
export const formatHoldingsCsv = (dataset: HoldingsDataset, rows: readonly HoldingsRow[], selected: ReadonlySet<HoldingsColumn>, now: Date) => {
    const columns = holdingsColumns[dataset].filter(column => selected.has(column));
    const data = rows.map(row => columns.map(column => csvCell(String(valueFor(row, column, now)))).join(','));
    const lines = [columns.join(','), ...data];
    return { fileName: `forever-atlas-holdings-${dataset}.csv`, content: lines.join('\r\n') + '\r\n' };
};
