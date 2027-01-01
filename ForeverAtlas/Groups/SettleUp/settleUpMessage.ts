// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { utf8Bytes } from '../RaidJobs/raidJobInput.ts';

const chatLineBytes = 255;

/** Packs whole payment phrases; two validated names, the amount and the wording fit on a line. */
export const settleUpMessage = (payments: readonly string[], noPayments: string): string => {
    if (!payments.length) return noPayments;
    const [first, ...rest] = payments;
    const lines: string[] = [];
    let line = first;
    for (const payment of rest) {
        const next = `${line}; ${payment}`;
        if (utf8Bytes(next) > chatLineBytes) {
            lines.push(line);
            line = payment;
        } else {
            line = next;
        }
    }
    return [...lines, line].join('\n');
};
