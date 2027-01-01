// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { parseCopper } from '../../Layout/Search/quickEntry.ts';
import { normalizeEntry } from '../repeatableShuffle.ts';
import type { SettleUpExpense } from './SettleUpExpense.ts';
import type { SettleUpInputIssue } from './SettleUpInputIssue.ts';
import { draftLines, nameTooLong } from './settleUpPlayers.ts';

export const maxPayments = 100;
export const maxPaymentGold = 1_000_000;
const maxPaymentCopper = maxPaymentGold * 10_000;

const readAmount = (text: string): number | undefined => {
    const [first, ...rest] = text.trim().split(/\s+/);
    const tokens = [first];
    for (const word of rest) {
        // Find the amount tokens, but leave all validation and conversion to parseCopper.
        if (!/^[+-]?[\d.,]+[gskc][\d.,gskc]*$/i.test(word)) break;
        tokens.push(word);
    }
    const copper = parseCopper(tokens.join(''));
    return copper !== undefined && copper <= maxPaymentCopper ? copper : undefined;
};

const readDetails = (text: string) => {
    let depth = 0;
    let lastOpen = 0;
    for (let index = 0; index < text.length; index++) {
        if (text[index] === '(') {
            if (depth === 0) lastOpen = index;
            depth++;
        } else if (text[index] === ')' && --depth < 0) return undefined;
    }
    if (depth !== 0) return undefined;
    if (!text.endsWith(')')) return { amountText: text };
    const names = text.slice(lastOpen + 1, -1).split(',').map(name => name.trim());
    return names.every(Boolean) ? { amountText: text.slice(0, lastOpen), names } : undefined;
};

const readExpense = (line: string, lineNumber: number, players: ReadonlyMap<string, number>): SettleUpExpense | SettleUpInputIssue => {
    const location = { field: 'payments' as const, lines: [lineNumber] };
    const colon = line.indexOf(':');
    if (colon <= 0) return { ...location, kind: 'unreadable' };
    const payerName = line.slice(0, colon).trim();
    const details = readDetails(line.slice(colon + 1).trim());
    if (!details) return { ...location, kind: 'unreadable' };
    const copper = readAmount(details.amountText);
    if (copper === undefined) return { ...location, kind: 'amount' };

    const payer = players.get(normalizeEntry(payerName));
    if (nameTooLong(payerName)) return { ...location, kind: 'nameLength' };
    if (payer === undefined) return { ...location, kind: 'unknownPlayer', name: payerName };
    if (!details.names) return { payer, copper };

    const sharers = new Set<number>();
    for (const name of details.names) {
        const player = players.get(normalizeEntry(name));
        if (nameTooLong(name)) return { ...location, kind: 'nameLength' };
        if (player === undefined) return { ...location, kind: 'unknownPlayer', name };
        if (sharers.has(player)) return { ...location, kind: 'duplicateSharer' };
        sharers.add(player);
    }
    return { payer, copper, sharers: [...sharers] };
};

export const readPayments = (draft: string, players: ReadonlyMap<string, number>) => {
    const expenses: SettleUpExpense[] = [];
    const issues: SettleUpInputIssue[] = [];
    let count = 0;
    for (const [index, raw] of draftLines(draft).entries()) {
        const line = raw.trim();
        if (!line) continue;
        if (++count > maxPayments) {
            issues.push({ field: 'payments', kind: 'paymentLimit', lines: [index + 1] });
            break;
        }
        const expense = readExpense(line, index + 1, players);
        if ('kind' in expense) issues.push(expense);
        else expenses.push(expense);
    }
    return { expenses, issues };
};
