// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

const english = {
    heading: 'Own sales and content events',
    empty: 'No sourced sales or confirmed content events in this range.',
    unavailable: 'Sale and content markers could not be loaded.',
    sale: 'Own sale',
    content: 'Content event',
    saleDetails: '{quantity} units · {net} net · {unit} net per unit · Ledger: {category} ({source})',
    contentDetails: '{status} · {assertion}',
    saleNote: 'Diamonds mark recorded sales. Diamonds below the plot show dates only when the unit amount cannot be shown on the ask scale. Net proceeds exclude returned deposits; they are not asking prices. Character-linked sales use the seller’s recorded market.',
    mailNote: 'Auction mail dates are invoice observations, not the time of sale.',
    contentNote: 'Long dashed lines mark verified effective dates. Timing alone does not establish what caused a price change. For tentative and other unplotted events, see the',
    timeline: 'content timeline',
};

const norwegianBokmal = {
    heading: 'Egne salg og innholdshendelser',
    empty: 'Ingen salg med kilde eller bekreftede innholdshendelser i dette tidsrommet.',
    unavailable: 'Kunne ikke laste salgs- og innholdsmarkørene.',
    sale: 'Eget salg',
    content: 'Innholdshendelse',
    saleDetails: '{quantity} enheter · {net} netto · {unit} netto per enhet · Regnskap: {category} ({source})',
    contentDetails: '{status} · {assertion}',
    saleNote: 'Ruter markerer registrerte salg. Ruter under diagrammet viser bare dato når enhetsbeløpet ikke kan vises på prisaksen. Netto salgsinntekt utelater tilbakebetalt depositum og er ikke en prisantydning. Salg knyttet til en karakter bruker karakterens registrerte marked.',
    mailNote: 'Datoer fra auksjonspost viser når kvitteringen ble observert, ikke når salget skjedde.',
    contentNote: 'Lange stiplede linjer markerer bekreftede virkningsdatoer. Tidspunktene alene viser ikke hva som forårsaket en prisendring. Foreløpige og andre hendelser som ikke vises her, finner du i',
    timeline: 'innholdstidslinjen',
};

export const chartAnnotationsText = defineTranslations('en', english, { nb: norwegianBokmal });
