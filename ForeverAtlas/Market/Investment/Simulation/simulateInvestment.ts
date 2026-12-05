// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { parsePrice } from '../../marketFormat';

const basisPointsPerWhole = 10_000;

export const isCopperAmount = (copper: number | undefined, minimum: number): copper is number =>
    copper !== undefined && Number.isSafeInteger(copper) && copper >= minimum;

export const parseScenarioPrice = (text: string, minimum: number): number | undefined => {
    const copper = parsePrice(text);
    return isCopperAmount(copper, minimum) ? copper : undefined;
};

export const parseSaleFeeBasisPoints = (text: string): number | undefined => {
    const match = /^(\d{1,3})(?:\.(\d{1,2}))?$/.exec(text.trim());
    if (!match) return undefined;

    const basisPoints = Number(match[1]) * 100 + Number((match[2] ?? '').padEnd(2, '0'));
    return basisPoints <= basisPointsPerWhole ? basisPoints : undefined;
};

const sellingFee = (grossCopper: number, feeBasisPoints: number) => {
    // Split off the remainder so the percentage stays exact even when gross times basis points would overflow.
    const remainder = grossCopper % basisPointsPerWhole;
    return ((grossCopper - remainder) / basisPointsPerWhole) * feeBasisPoints
        + Math.ceil(remainder * feeBasisPoints / basisPointsPerWhole);
};

export const simulateInvestment = (
    entryCopper: number,
    { budgetCopper, expenseCopper, feeBasisPoints }: { budgetCopper: number; expenseCopper: number; feeBasisPoints: number },
    { downside, base, upside }: { downside: number; base: number; upside: number }
) => {
    if (downside > base || base > upside) {
        return { ok: false as const, problem: 'Enter exit prices in order: downside ≤ base ≤ upside.' };
    }

    const quantity = Math.floor((budgetCopper - expenseCopper) / entryCopper);
    if (quantity < 1) {
        return { ok: false as const, problem: 'Budget must cover the fixed expenses and at least one unit at the entry ask.' };
    }
    if (!Number.isSafeInteger(quantity * upside)) {
        return { ok: false as const, problem: 'The exit proceeds are too large. Use a smaller budget or exit price.' };
    }

    const purchaseCopper = quantity * entryCopper;
    const outlayCopper = purchaseCopper + expenseCopper;
    const outcomes = [
        { label: 'Downside', exitCopper: downside },
        { label: 'Base', exitCopper: base },
        { label: 'Upside', exitCopper: upside },
    ].map(({ label, exitCopper }) => {
        const grossCopper = quantity * exitCopper;
        const feeCopper = sellingFee(grossCopper, feeBasisPoints);
        return { label, exitCopper, grossCopper, feeCopper, netCopper: grossCopper - feeCopper - outlayCopper };
    });

    return { ok: true as const, quantity, purchaseCopper, expenseCopper, unspentCopper: budgetCopper - outlayCopper, outcomes };
};
