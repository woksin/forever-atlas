// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface SeenPrice {
    askCopper?: number | null;
    observedAt: Date | string;
    latestAsk?: { copper: number; observedAt: Date | string } | null;
}

export type AbsenceEvidence =
    | { kind: 'listed' }
    | { kind: 'never' }
    | { kind: 'absent'; scannedAt: Date | string; lastSeen?: { copper: number; at: Date | string } };

/** What a row without a current ask can still say: the scan that missed it and its last observed ask, or that it was never seen. */
export const absenceEvidence = (price: SeenPrice | undefined): AbsenceEvidence => {
    if (!price) return { kind: 'never' };
    if (price.askCopper != null) return { kind: 'listed' };
    const last = price.latestAsk;
    return {
        kind: 'absent',
        scannedAt: price.observedAt,
        lastSeen: last ? { copper: last.copper, at: last.observedAt } : undefined,
    };
};
