// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const addonCostText = defineTranslations('en', {
    heading: 'Forever Atlas addon cost',
    answer: 'Is Atlas slowing the game down? Unknown. These numbers alone cannot tell.',
    note: 'Partial, unverified readings. Memory and total CPU time are cached by the client; the SavedVariables size is an estimate, not the file size. Use /atlas cost (or /fatlas cost), then log out and import to see a new reading.',
    empty: 'No characters in this workspace.',
    unknown: 'Unknown',
    character: 'Character',
    observedAt: 'Read at',
    memory: 'Memory (KiB)',
    cpu: 'Total CPU time (ms)',
    saved: 'SavedVariables estimate (bytes)',
}, {
    nb: {
        heading: 'Ressursbruk for Forever Atlas-tillegget',
        answer: 'Gjør Atlas spillet tregere? Ukjent. Tallene alene gir ikke svar.',
        note: 'Delvise, ubekreftede målinger. Klienten mellomlagrer minnebruk og samlet CPU-tid. Størrelsen på SavedVariables er et anslag, ikke filstørrelsen. Bruk /atlas cost (eller /fatlas cost), logg ut og importer for å se en ny måling.',
        empty: 'Ingen karakterer i dette arbeidsområdet.',
        unknown: 'Ukjent',
        character: 'Karakter',
        observedAt: 'Avlest',
        memory: 'Minne (KiB)',
        cpu: 'Samlet CPU-tid (ms)',
        saved: 'Anslått størrelse på SavedVariables (byte)',
    },
});
