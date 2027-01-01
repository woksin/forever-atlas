// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const copperPerUnit: Record<string, number> = { g: 10000, s: 100, c: 1, k: 10000000 };
const maximumDigits = 9;

/** Compact coin amounts such as `1g20s` or `1.5k`, limited to whole, safe copper. */
export const parseCopper = (text: string, allowZero = false): number | undefined => {
    const token = text.trim().toLowerCase();
    if (!/^(?:\d+(?:[.,]\d+)?[gskc])+$/.test(token)) return undefined;
    const seen = new Set<string>();
    let total = 0;
    for (const [, whole, fraction = '', unit] of token.matchAll(/(\d+)(?:[.,](\d+))?([gskc])/g)) {
        if (seen.has(unit) || whole.length > maximumDigits || fraction.length > maximumDigits) return undefined;
        seen.add(unit);
        const scale = 10 ** fraction.length;
        const fractional = Number(fraction) * copperPerUnit[unit];
        if (fractional % scale !== 0) return undefined;
        total += Number(whole) * copperPerUnit[unit] + fractional / scale;
    }
    return (allowZero || total > 0) && Number.isSafeInteger(total) ? total : undefined;
};

/** Also allow spaces between coins, as in `1g 20s`. */
export const parseMoney = (text: string, allowZero = false) => parseCopper(text.replace(/([gskc])\s+(?=\d)/gi, '$1'), allowZero);

/** Unsigned numbers with a decimal point or comma, or digits only for whole numbers. */
export const parseAmount = (text: string, maximum: number, whole = false, allowZero = false): number | undefined => {
    const pattern = whole ? /^\d+$/ : /^(?:\d+(?:[.,]\d+)?|[.,]\d+)$/;
    if (!pattern.test(text)) return undefined;
    const value = Number(text.replace(',', '.'));
    return (allowZero || value > 0) && value <= maximum ? value : undefined;
};
