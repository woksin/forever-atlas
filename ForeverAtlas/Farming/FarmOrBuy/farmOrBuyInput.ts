// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { parseCopper } from '../../Layout/Search/quickEntry.ts';
import { planAtChance, planAtRate } from './farmOrBuy.ts';
import type { FarmOrBuyDraft } from './FarmOrBuyDraft.ts';
import type { FarmOrBuyResult } from './FarmOrBuyResult.ts';

const parseMoney = (text: string) => parseCopper(text.replace(/([gskc])\s+(?=\d)/gi, '$1'));

const parsePositive = (text: string, maximum: number, whole = false) => {
    const pattern = whole ? /^\d+$/ : /^(?:\d+(?:[.,]\d+)?|[.,]\d+)$/;
    if (!pattern.test(text)) return undefined;
    const value = Number(text.replace(',', '.'));
    return value > 0 && value <= maximum ? value : undefined;
};

export const planFarmOrBuy = (draft: FarmOrBuyDraft): FarmOrBuyResult => {
    const fields: Exclude<keyof FarmOrBuyDraft, 'useDropChance'>[] = [];
    const read = (field: typeof fields[number], parse: (text: string) => number | undefined) => {
        const text = draft[field].trim();
        if (!text) return undefined;
        const value = parse(text);
        if (value === undefined) fields.push(field);
        return value;
    };

    const price = read('price', parseMoney);
    const need = read('need', text => parsePositive(text, 10_000, true));
    const rate = draft.useDropChance ? undefined : read('rate', text => parsePositive(text, 100_000));
    const chance = draft.useDropChance ? read('chance', text => parsePositive(text, 100)) : undefined;
    const minutes = draft.useDropChance ? read('minutes', text => parsePositive(text, 600)) : undefined;
    const income = read('income', parseMoney);

    if (fields.length > 0) return { state: 'invalid', fields };
    if (price === undefined || need === undefined) return { state: 'empty' };
    if (rate !== undefined) return { state: 'ready', plan: planAtRate(price, need, rate, income) };
    if (chance !== undefined && minutes !== undefined) return { state: 'ready', plan: planAtChance(price, need, chance, minutes, income) };
    return { state: 'empty' };
};
