// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const liquidationText = defineTranslations('en', {
    title: 'Liquidation estimate',
    range: '{low}–{high}',
    noRange: 'No estimate available',
    coverage: '{priced} priced at auction · {vendorOnly} vendor-only · {unpriced} unpriced',
    market: 'Auction market: {market}',
    oldestPrice: 'Oldest dated price used: {age}',
    noDate: 'No dated price used',
    contributors: 'Top contributors by upper estimate (up to 10)',
    contributor: '{item} × {quantity}: {range}',
    item: 'Item #{id}',
    method: 'Lower: vendor value plus the gain over vendor value supported by your past sales at a similar price. Upper: latest ask from this workspace’s scans less a {cut} auction cut, or vendor value if higher. Asking prices are not sales; deposits are not included.',
    scope: 'Counts distinct item IDs in observed bags, banks and eligible mail attachments before reserves. Excludes equipped gear, listed auctions, guild bank and inbox gold. Item types with any bound or known untradeable copies excluded: {excluded}. Unknown binding is not treated as bound.',
    separate: 'Potential proceeds only. Not added to gold balances or goals.',
}, {
    'nb': {
        title: 'Anslag ved salg av beholdningen',
        range: '{low}–{high}',
        noRange: 'Kan ikke beregne et anslag',
        coverage: '{priced} med auksjonspris · {vendorOnly} kun salgspris til kjøpmann · {unpriced} uten pris',
        market: 'Auksjonsmarked: {market}',
        oldestPrice: 'Eldste daterte pris i anslaget: {age}',
        noDate: 'Ingen daterte priser i anslaget',
        contributors: 'Største bidrag til øvre anslag (opptil 10)',
        contributor: '{item} × {quantity}: {range}',
        item: 'Gjenstand #{id}',
        method: 'Nedre: salgspris til kjøpmann pluss merinntekt basert på egne salg til lignende pris. Øvre: siste prisforlangende fra skanningene i dette arbeidsområdet minus {cut} i auksjonsgebyr, eller salgspris til kjøpmann hvis den er høyere. Prisforlangende er ikke gjennomførte salg. Depositum er ikke med.',
        scope: 'Teller unike gjenstands-ID-er i observerte vesker, banker og kvalifiserte postvedlegg før reservasjoner. Utstyr i bruk, gjenstander på auksjon, klanbanken og gull i innboksen er ikke med. Gjenstandstyper der bundne eller ikke-omsettelige eksemplarer er utelatt: {excluded}. Ukjent binding regnes ikke som bundet.',
        separate: 'Kun mulig salgsinntekt. Legges ikke til gullbeholdning eller mål.',
    },
});
