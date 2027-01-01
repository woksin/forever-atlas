// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { parseAmount, parseMoney } from '../../Design/calculatorInput.ts';
import type { CraftForPlayerDraft } from './CraftForPlayerDraft.ts';
import type { CraftQuoteResult } from './CraftQuoteResult.ts';
import { calculateCraftQuote, maxCopper, unitsPerMinute } from './calculateCraftQuote.ts';
import { parseCraftMaterials } from './parseCraftMaterials.ts';

export const maxCraftItemLength = 80;

export const readCraftMinutes = (raw: string): number | undefined => {
    const text = raw.trim();
    if (/[.,]\d{10}/.test(text)) return undefined;
    return parseAmount(text, 600, false, true);
};

export const quoteFromDraft = (draft: CraftForPlayerDraft): CraftQuoteResult => {
    const fields: Exclude<keyof CraftForPlayerDraft, 'item' | 'materials'>[] = [];
    const read = (field: typeof fields[number], parse: (text: string) => number | undefined, required = false) => {
        const text = draft[field].trim();
        if (!text && !required) return undefined;
        const value = parse(text);
        if (value === undefined) fields.push(field);
        return value;
    };
    const readMoney = (text: string) => parseMoney(text, true);
    const minutes = read('minutes', readCraftMinutes) ?? 0;
    const hourly = read('hourly', readMoney, minutes > 0) ?? 0;
    const extra = read('extra', readMoney) ?? 0;
    const offer = read('offer', readMoney);
    const materials = parseCraftMaterials(draft.materials);

    if ('unreadLines' in materials) return { state: 'invalid', fields, unreadLines: materials.unreadLines };
    if (fields.length) return { state: 'invalid', fields, unreadLines: [] };
    const time = BigInt(Math.round(minutes * unitsPerMinute));
    const quote = calculateCraftQuote(materials.copper, time, BigInt(hourly), BigInt(extra), offer === undefined ? undefined : BigInt(offer));
    if (quote.askingCopper > maxCopper) return { state: 'tooLarge' };
    if (quote.askingCopper === 0n && !offer) return { state: 'empty' };
    return { state: 'ready', quote };
};
