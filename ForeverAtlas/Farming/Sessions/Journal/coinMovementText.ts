// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const coinMovementText = defineTranslations('en', {
    title: 'Observed purse movement',
    note: 'Grouped by the window open at the time, not confirmed transactions or profit. Unverified on Forever.',
    partial: 'The reading has gaps; totals may be incomplete.',
    window: 'Open window',
    goldIn: 'Gold in',
    goldOut: 'Gold out',
    vendor: 'Vendor',
    mailbox: 'Mailbox',
    trade: 'Trade',
    auctionHouse: 'Auction house',
    questTurnIn: 'Quest turn-in',
    loot: 'Loot receipt',
    other: 'Other',
    unknown: 'Unknown',
}, {
    nb: {
        title: 'Observerte gullbevegelser',
        note: 'Gruppert etter hvilket vindu som var åpent, ikke bekreftede transaksjoner eller fortjeneste. Ikke verifisert i Forever.',
        partial: 'Avlesningen har hull; summene kan være ufullstendige.',
        window: 'Åpent vindu',
        goldIn: 'Gull inn',
        goldOut: 'Gull ut',
        vendor: 'Selger',
        mailbox: 'Postkasse',
        trade: 'Handel',
        auctionHouse: 'Auksjonshus',
        questTurnIn: 'Innlevering av oppdrag',
        loot: 'Lootmottak',
        other: 'Annet',
        unknown: 'Ukjent',
    },
});
