// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { parseAmount, parseMoney } from '../../Design/calculatorInput.ts';

const materialsLine = /^(\S+)\s+x\s+(\S+)\s+(.+)$/i;
// Reject a second coin word rather than mistaking part of a spaced price for the name.
const startsWithCoin = /^[+-]?(?:\d+(?:[.,]\d+)?[gskc])+(?:\s|$)/i;

/** Read `4 x 12s Mageweave Cloth`. Return line numbers instead of a partial total on bad input. */
export const parseCraftMaterials = (text: string): { copper: bigint } | { unreadLines: number[] } => {
    let copper = 0n;
    const unreadLines: number[] = [];
    for (const [index, raw] of text.split(/\r\n?|\n/).entries()) {
        const line = raw.trim();
        if (!line) continue;
        const match = materialsLine.exec(line);
        const quantity = match && parseAmount(match[1], 10_000, true);
        const price = match && parseMoney(match[2], true);
        if (!match || !quantity || price == null || startsWithCoin.test(match[3])) {
            unreadLines.push(index + 1);
            continue;
        }
        copper += BigInt(quantity) * BigInt(price);
    }
    return unreadLines.length ? { unreadLines } : { copper };
};
