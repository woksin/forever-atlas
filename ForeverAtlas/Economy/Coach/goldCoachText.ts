// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const goldCoachText = defineTranslations('en', {
    title: 'Gold Coach', loading: 'Loading workspaces…', failed: 'Could not load workspaces.', workspace: 'Select a workspace to see its Gold Coach.',
    headline: 'Last {days} days: recorded net ≈ {range} gold{source}.', largestIncome: '; {share} of income from {category}',
    noLedger: 'Last {days} days: recorded net unknown (no counted ledger entries).',
    basis: 'Counted ledger cash only, rounded to whole gold. Not an account valuation. As of {date}.', demo: 'Demo observations are not used for coaching.',
    mix: 'Income and spending mix', mixBasis: 'Share of recorded income or spending, by category.', category: 'Category', direction: 'Direction',
    amount: 'Amount', share: 'Share', income: 'Income', expense: 'Spending', unknown: 'Unknown',
    rates: 'Recorded gold per hour', sessions: 'Not enough sessions ({count} rated; 3 needed).', rate: '{range} gold/h · {count} rated sessions',
    leaks: 'Possible leaks', fees: 'Recorded auction fees and deposits: {amount}', repairs: 'Recorded repairs: {amount}',
    expiry: '{expired} expired / {sold} sold ({sample} outcomes){rate}', expiryRate: ' · {rate} observed expiry',
    plays: 'Three plays this week', noPlays: 'No supported plays yet.',
    activityPlay: 'Repeat {activity}', activityWhy: 'Best supported low bound: {rate}. Past results, not a forecast.',
    heldPlay: 'Compare uses for held items', heldWhy: '{quantity} held · {use}: {best} each vs {vendor} from a vendor. Best-use comparison, not a guaranteed return.',
    sell: 'Auction sale', craft: 'Crafting', higherPlay: 'Review a higher price band',
    higherWhy: '{sold} of {sample} listings sold above the market reference ({rate}). Review the observed band before deciding.',
}, {
    nb: {
        title: 'Gulltrener', loading: 'Laster arbeidsområder…', failed: 'Kunne ikke laste arbeidsområder.', workspace: 'Velg et arbeidsområde for å se gulltreneren.',
        headline: 'Siste {days} dager: registrert netto ≈ {range} gull{source}.', largestIncome: '; {share} av inntektene fra {category}',
        noLedger: 'Siste {days} dager: registrert netto er ukjent (ingen medregnede regnskapsposter).',
        basis: 'Bare medregnede beløp fra regnskapet, avrundet til hele gull. Ikke en verdivurdering av kontoen. Per {date}.', demo: 'Demodata brukes ikke til råd.',
        mix: 'Inntekter og utgifter', mixBasis: 'Andel av registrerte inntekter eller utgifter, per kategori.', category: 'Kategori', direction: 'Retning',
        amount: 'Beløp', share: 'Andel', income: 'Inntekter', expense: 'Utgifter', unknown: 'Ukjent',
        rates: 'Registrert gull per time', sessions: 'Ikke nok økter ({count} målt; 3 kreves).', rate: '{range} gull/t · {count} målte økter',
        leaks: 'Mulige lekkasjer', fees: 'Registrerte auksjonsgebyrer og depositum: {amount}', repairs: 'Registrerte reparasjoner: {amount}',
        expiry: '{expired} utløpt / {sold} solgt ({sample} utfall){rate}', expiryRate: ' · {rate} observert utløpt',
        plays: 'Tre forslag for uken', noPlays: 'Foreløpig er det ikke nok grunnlag for forslag.',
        activityPlay: 'Gjenta {activity}', activityWhy: 'Beste observerte nedre grense: {rate}. Tidligere resultater, ikke en prognose.',
        heldPlay: 'Sammenlign bruksområder for varer du har', heldWhy: '{quantity} i beholdning · {use}: {best} per enhet mot {vendor} hos forhandler. En sammenligning, ikke garantert avkastning.',
        sell: 'Auksjonssalg', craft: 'Produksjon', higherPlay: 'Se på et høyere prisintervall',
        higherWhy: '{sold} av {sample} oppføringer ble solgt over markedsreferansen ({rate}). Se på det observerte intervallet før du bestemmer deg.',
    },
});
