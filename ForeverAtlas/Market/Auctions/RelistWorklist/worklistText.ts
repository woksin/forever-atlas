// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const worklistText = defineTranslations('en', {
    title: 'Relist worklist',
    scope: 'Check these listings in game before relisting by hand. The list covers retained auctions that are undercut, due within {hours} hours, or past their scheduled end. A scheduled end does not confirm an unsold return.',
    ranking: 'Value at risk is the latest comparable unit ask × stack quantity, not expected proceeds or a loss. The ask may be your own and may not cover the full stack. Stale listings and rows without a comparable ask are not ranked.',
    history: 'The band compares your last unit buyout with the current ask. Sell-through is observed workspace history for the same item and band over {days} days (at least {minimum} matching outcomes), not a forecast.',
    empty: 'No retained listings are known to be undercut, due soon or past their scheduled end. Import a fresh auction snapshot to check again.',
    review: 'Why check',
    value: 'Value at risk (stack)',
    sellThrough: 'Sell-through band',
    stale: 'Listing observation stale or undated',
    askContext: 'Ask shown for context only',
    unranked: 'Not ranked',
    sample: '{rate} sold · {count} outcomes',
    reasons: {
        scheduledEndPassed: 'Scheduled end passed',
        undercut: 'Undercut in snapshot',
        endingSoon: 'Ending soon',
    },
    bands: { below: 'Below the ask', near: 'Near the ask', above: 'Above the ask' },
}, {
    nb: {
        title: 'Arbeidsliste for nye oppføringer',
        scope: 'Sjekk disse oppføringene i spillet før du legger dem ut på nytt for hånd. Listen viser lagrede auksjoner som er underbudt, utløper innen {hours} timer eller har passert planlagt utløp. Planlagt utløp bekrefter ikke at varen er returnert usolgt.',
        ranking: 'Verdi i fare er siste sammenlignbare salgspris per enhet × antall i stabelen, ikke forventet inntekt eller tap. Prisen kan være fra din egen oppføring og dekker ikke nødvendigvis hele stabelen. Foreldede oppføringer og rader uten sammenlignbar pris rangeres ikke.',
        history: 'Prisbåndet sammenligner din sist observerte kjøp nå-pris per enhet med gjeldende salgspris. Salgsandelen bygger på observerte utfall i arbeidsområdet for samme vare og prisbånd de siste {days} dagene (minst {minimum} samsvarende utfall). Den er ikke en prognose.',
        empty: 'Ingen lagrede oppføringer er kjent som underbudt, snart utløpt eller forbi planlagt utløp. Importer et nytt øyeblikksbilde av auksjonene for å sjekke igjen.',
        review: 'Hvorfor sjekke',
        value: 'Verdi i fare (stabel)',
        sellThrough: 'Salgsandel per prisbånd',
        stale: 'Foreldet eller udatert observasjon',
        askContext: 'Prisen vises kun som kontekst',
        unranked: 'Ikke rangert',
        sample: '{rate} solgt · {count} utfall',
        reasons: {
            scheduledEndPassed: 'Planlagt utløp passert',
            undercut: 'Underbudt i øyeblikksbildet',
            endingSoon: 'Utløper snart',
        },
        bands: { below: 'Under salgsprisen', near: 'Nær salgsprisen', above: 'Over salgsprisen' },
    },
});
