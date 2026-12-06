// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const auctionAssumptionText = defineTranslations('en', {
    title: 'Workspace auction fee assumptions',
    label: 'Assumed, not verified on Forever',
    help: 'Defaults use a Classic-era faction auction example: 5% cut and 15% of the stack’s vendor sell value. Adjust for your house and listing duration. Recorded market values override defaults; recent matching sale invoices take precedence for the deposit amount. A sale is assumed to refund its deposit; the conservative net scenario allows for one failed listing before a sale.',
    cut: 'Auction house cut (%)',
    model: 'Deposit per listing',
    models: { 'vendor-value': 'Percent of vendor sell value', flat: 'Fixed copper per stack', none: 'No deposit' },
    vendorPercent: 'Vendor sell value (%)',
    copper: 'Copper per stack',
    save: 'Save assumptions',
    saved: 'Auction fee assumptions saved.',
    failure: 'Could not save auction fee assumptions.',
}, {
    nb: {
        title: 'Forutsetninger for auksjonsgebyrer i arbeidsområdet',
        label: 'Antatt, ikke bekreftet på Forever',
        help: 'Standardverdiene bruker et eksempel fra Classic for fraksjonens auksjonshus: 5 % provisjon og 15 % av stabelens salgsverdi hos forhandler. Tilpass til auksjonshuset og varigheten. Registrerte markedsverdier overstyrer standardverdiene. Nylige salgskvitteringer for tilsvarende stabler har forrang for depositumet. Vi antar at depositumet returneres ved salg. Det forsiktige nettoanslaget regner med ett mislykket forsøk før salg.',
        cut: 'Auksjonshusets provisjon (%)',
        model: 'Depositum per oppføring',
        models: { 'vendor-value': 'Prosent av salgsverdien hos forhandler', flat: 'Fast beløp i kobber per stabel', none: 'Uten depositum' },
        vendorPercent: 'Salgsverdi hos forhandler (%)',
        copper: 'Kobber per stabel',
        save: 'Lagre forutsetninger',
        saved: 'Forutsetningene for auksjonsgebyrer er lagret.',
        failure: 'Kunne ikke lagre forutsetningene for auksjonsgebyrer.',
    },
});
