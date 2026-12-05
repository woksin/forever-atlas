// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const mailRoutingText = defineTranslations('en', {
    reserve: {
        explanation: 'The workspace reserve is kept once across sources in listed order. Each source keeps the largest of its share, the rule’s keep amount and its own restock target.',
        held: 'Held here for workspace reserve',
        bags: 'Bags',
        bank: 'Bank',
        split: '{bags} bags, {bank} bank',
    },
}, {
    nb: {
        reserve: {
            explanation: 'Arbeidsområdets reserve fordeles én gang på kildene i vist rekkefølge. Hver kilde beholder det største av sin andel, antallet regelen holder av, og sitt eget påfyllingsmål.',
            held: 'Holdes her til arbeidsområdets reserve',
            bags: 'Vesker',
            bank: 'Bank',
            split: '{bags} i vesker, {bank} i bank',
        },
    },
});
