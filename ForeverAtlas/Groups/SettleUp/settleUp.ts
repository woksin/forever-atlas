// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SettleUpExpense } from './SettleUpExpense.ts';
import type { SettleUpPlan } from './SettleUpPlan.ts';
import type { SettleUpResult } from './SettleUpResult.ts';
import type { SettleUpTransfer } from './SettleUpTransfer.ts';
import { readPayments } from './settleUpInput.ts';
import { readPlayers } from './settleUpPlayers.ts';

const splitShares = (names: readonly string[], expenses: readonly SettleUpExpense[]): SettleUpPlan['players'] => {
    const players = names.map(name => ({ name, paid: 0, share: 0, balance: 0, extra: 0 }));
    const everyone = names.map((_, order) => order);
    for (const { payer, copper, sharers = everyone } of expenses) {
        players[payer].paid += copper;
        const remainder = copper % sharers.length;
        const base = (copper - remainder) / sharers.length;
        for (const index of sharers) players[index].share += base;
        if (remainder === 0) continue;

        const priority = [...sharers].sort((left, right) => players[left].extra - players[right].extra || left - right);
        for (const index of priority.slice(0, remainder)) {
            players[index].extra++;
            players[index].share++;
        }
    }
    return players.map(player => ({ ...player, balance: player.paid - player.share }));
};

const settleBalances = (players: SettleUpPlan['players']): SettleUpTransfer[] => {
    const amounts = players.map(({ name, balance }, order) => ({ name, order, amount: Math.abs(balance) }));
    const debtors = amounts.filter(({ order }) => players[order].balance < 0);
    const creditors = amounts.filter(({ order }) => players[order].balance > 0);
    const payments: SettleUpTransfer[] = [];
    const pay = (debtor: typeof amounts[number], creditor: typeof amounts[number]) => {
        const copper = Math.min(debtor.amount, creditor.amount);
        payments.push({ from: debtor.name, to: creditor.name, copper });
        debtor.amount -= copper;
        creditor.amount -= copper;
    };

    for (const debtor of debtors) {
        const exact = creditors.find(creditor => creditor.amount === debtor.amount);
        if (exact) pay(debtor, exact);
    }

    const largestFirst = (left: typeof amounts[number], right: typeof amounts[number]) => right.amount - left.amount || left.order - right.order;
    while (debtors.length && creditors.length) {
        const [debtor] = debtors.sort(largestFirst);
        const [creditor] = creditors.sort(largestFirst);
        if (!debtor.amount || !creditor.amount) break;
        pay(debtor, creditor);
    }
    return payments;
};

/** Produces a settlement only after the whole draft has been validated. */
export const planSettleUp = (playersDraft: string, paymentsDraft: string): SettleUpResult => {
    const { names, byKey, issues: playerIssues } = readPlayers(playersDraft);
    if (playerIssues.length) return { state: 'invalid', issues: playerIssues };
    if (!names.length) return { state: 'empty' };
    const { expenses, issues } = readPayments(paymentsDraft, byKey);
    if (issues.length) return { state: 'invalid', issues };
    if (!expenses.length) return { state: 'empty' };

    const players = splitShares(names, expenses);
    return { state: 'ready', plan: {
        totalPaid: players.reduce((total, { paid }) => total + paid, 0),
        players,
        payments: settleBalances(players),
    } };
};
