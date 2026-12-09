// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const guildBankText = defineTranslations('en', {
    title: 'Guild bank (reference)',
    notice: 'Only viewed tabs are shown. Unviewed tabs are unknown, not empty. These observations do not count toward holdings, reservations, restock gaps, net worth or goals.',
    noTabs: 'No guild bank tabs have been observed.',
    tab: '{guild} · {tab} · viewed by {viewer} · observed {age}',
    emptyTab: 'No items were visible when this tab was observed.',
    itemId: 'Item #{id}',
    quantity: 'Quantity: {count}',
}, {
    nb: {
        title: 'Laugslager (referanse)',
        notice: 'Bare viste faner er med. Faner som ikke er vist, er ukjente, ikke tomme. Observasjonene teller ikke med i beholdning, reservasjoner, påfyllingsbehov, nettoformue eller mål.',
        noTabs: 'Ingen faner i laugslageret er observert.',
        tab: '{guild} · {tab} · sett av {viewer} · observert {age}',
        emptyTab: 'Ingen gjenstander var synlige da fanen ble observert.',
        itemId: 'Gjenstand #{id}',
        quantity: 'Antall: {count}',
    },
});
