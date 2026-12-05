// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const vendorCaptureText = defineTranslations('en', {
    title: 'Vendor floor for owned stacks',
    headings: ['Item', 'Holding', 'Vendor floor', 'Auction estimate'],
    notice: 'Unverified client data. The vendor floor uses the client price at the bag or bank reading. The auction estimate uses the owner’s market; net is after the recorded cut and deposit loss for one listing. This compares prices, not the likelihood of selling or permission to sell claimed stock.',
    empty: 'No bag or bank stacks observed in this scope.',
    coverage: 'Vendor price unknown for {stacks} of {total} observed stacks ({units} units).',
    unknown: 'Unknown',
    itemId: 'Item #{id}',
    bags: 'Bags',
    bank: 'Bank',
    stale: 'Stale',
    bound: 'Observed as bound; cannot be auctioned',
    claims: 'This stock has claims or is protected',
    holding: '{character} · {location} · ×{count}',
    vendorAmount: '{unit} each · {stack} per stack',
    auctionAmount: '{unit} each · {net} net per stack',
    beatsNet: 'Vendor beats net auction',
    limited: 'First {count} stacks shown. Open the item in Inventory to narrow the comparison.',
}, {
    nb: {
        title: 'Selgerpris for egne stabler',
        headings: ['Gjenstand', 'Beholdning', 'Selgerpris', 'Auksjonsestimat'],
        notice: 'Ubekreftede klientdata. Selgerprisen er klientens pris da vesken eller banken ble lest av. Auksjonsestimatet bruker eierens marked; netto er etter registrert provisjon og tapt depositum for én oppføring. Dette er en prissammenligning, ikke en vurdering av salgssjansen eller en oppfordring til å selge reservert beholdning.',
        empty: 'Ingen stabler i vesker eller bank er observert i dette utvalget.',
        coverage: 'Ukjent selgerpris for {stacks} av {total} observerte stabler ({units} enheter).',
        unknown: 'Ukjent',
        itemId: 'Gjenstand #{id}',
        bags: 'Vesker',
        bank: 'Bank',
        stale: 'Utdatert',
        bound: 'Observert som bundet; kan ikke auksjoneres',
        claims: 'Beholdningen er reservert eller beskyttet',
        holding: '{character} · {location} · ×{count}',
        vendorAmount: '{unit} per enhet · {stack} per stabel',
        auctionAmount: '{unit} per enhet · {net} netto per stabel',
        beatsNet: 'Selgerpris er høyere enn netto på auksjon',
        limited: 'Viser de første {count} stablene. Åpne gjenstanden i Beholdning for å avgrense sammenligningen.',
    },
});
