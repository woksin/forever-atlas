// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const costBasisText = defineTranslations('en', {
    title: 'Cost basis per unit',
    basis: 'Weighted acquisition cost: {cost}',
    unknown: 'Unknown',
    noSources: 'No recorded acquisitions for this item.',
    source: '{name}: {cost} per unit · {records} records',
    unpriced: '{records} unpriced',
    sources: {
        auctionMail: 'Auction purchase mail',
        journalator: 'Journalator purchases',
        marketTrade: 'Trade journal purchases (including recorded fees)',
        farm: 'Farm expenses (allocated for mixed loot)',
        craft: 'Completed craft estimates (observed reagents at recorded purchase cost)',
    },
    ask: 'Latest ask: {price} per unit · {market} · {source} · {fact} · {time}',
    spread: '{minimum} (minimum) – {median} (median)',
    minimum: '{price} (minimum; median unknown)',
    noAsk: 'Latest ask: unknown for the selected market.',
    fixture: 'Demo',
    notFresh: 'Outside the freshness window',
    margin: 'Unrealized margin: {value} per unit, before selling fees',
    range: '{low} to {high}',
    lowOnly: '{low} at the minimum ask; upper end unknown',
    unknownMargin: 'Unrealized margin: unknown without a known cost and a fresh market ask.',
    caveat: 'Based on recorded acquisitions, not the cost of this stack. Asks are not sale proceeds.',
}, {
    nb: {
        title: 'Kostpris per enhet',
        basis: 'Vektet anskaffelseskostnad: {cost}',
        unknown: 'Ukjent',
        noSources: 'Ingen registrerte anskaffelser for denne gjenstanden.',
        source: '{name}: {cost} per enhet · {records} oppføringer',
        unpriced: '{records} uten kjent kostnad',
        sources: {
            auctionMail: 'Post om auksjonskjøp',
            journalator: 'Journalator-kjøp',
            marketTrade: 'Kjøp fra handelsjournalen (inkludert registrerte gebyrer)',
            farm: 'Utgifter fra farmøkter (fordelt ved blandet bytte)',
            craft: 'Anslag for fullførte produksjonstrinn (observerte materialer med registrert kjøpskostnad)',
        },
        ask: 'Siste prisantydning: {price} per enhet · {market} · {source} · {fact} · {time}',
        spread: '{minimum} (laveste) – {median} (median)',
        minimum: '{price} (laveste; ukjent median)',
        noAsk: 'Siste prisantydning: ukjent for det valgte markedet.',
        fixture: 'Demo',
        notFresh: 'Utenfor ferskhetsvinduet',
        margin: 'Urealisert margin: {value} per enhet, før salgsgebyrer',
        range: '{low} til {high}',
        lowOnly: '{low} ved laveste prisantydning; ukjent øvre grense',
        unknownMargin: 'Urealisert margin: ukjent uten kjent kostpris og fersk prisantydning.',
        caveat: 'Basert på registrerte anskaffelser, ikke kostprisen for denne stabelen. Prisantydninger er ikke salgsinntekter.',
    },
});
