// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const loginRouteText = defineTranslations('en', {
    title: 'Login route',
    note: 'Upcoming expiries come first, then due chores, upkeep and Today picks. These are suggestions from saved records, not live game data.',
    estimateNote: 'Estimated minutes cover switching characters and the first reason only. They are planning allowances, not measured times.',
    budget: '{minutes} min available in your Today preferences',
    noBudget: 'Session length unavailable; stops are shown without a time budget.',
    loading: 'Loading login route evidence…',
    unavailable: 'Some evidence could not be loaded. The route may be incomplete.',
    empty: 'No due login stops in the available records.',
    inSession: 'This session',
    later: 'Outside this session’s budget',
    verify: 'Verify first',
    stale: 'Stale data · verify first',
    oldCharacter: 'Refresh the last character observation',
    reset: 'Recorded reset has passed: {label} ({time}). Verify availability.',
    expiringAuctions: 'Review auctions before they end (earliest recorded end: {time})',
    undercutAuctions: 'Review undercut auctions for relisting',
    passedAuctions: 'Check auctions whose scheduled end has passed ({time}). This does not confirm an unsold return.',
    range: 'Estimated {range} min',
    more: 'More reasons ({count})',
    about: 'About this route',
    showOthers: 'Show other characters ({count})',
    hideOthers: 'Hide other characters ({count})',
    othersToVerify: '{count} of them to verify first',
}, {
    nb: {
        title: 'Innloggingsrekkefølge',
        note: 'Forestående utløp kommer først, deretter forfalte gjøremål, vedlikehold og dagens forslag. Forslagene bygger på lagrede data, ikke på direkte spilldata.',
        estimateNote: 'Anslaget dekker bytte av karakter og bare det første gjøremålet. Tiden er satt av til planlegging, ikke målt i spillet.',
        budget: '{minutes} min tilgjengelig i innstillingene for I dag',
        noBudget: 'Øktlengden er ikke tilgjengelig. Rekkefølgen vises uten tidsbudsjett.',
        loading: 'Laster grunnlaget for innloggingsrekkefølgen …',
        unavailable: 'Kunne ikke laste hele grunnlaget. Det kan mangle stopp i rekkefølgen.',
        empty: 'Ingen forfalte gjøremål for karakterene i de tilgjengelige dataene.',
        inSession: 'Denne økten',
        later: 'Utenfor tidsbudsjettet for denne økten',
        verify: 'Sjekk først',
        stale: 'Utdaterte data · sjekk først',
        oldCharacter: 'Oppdater siste observasjon av karakteren',
        reset: 'Registrert tilbakestillingstidspunkt er passert: {label} ({time}). Sjekk tilgjengeligheten.',
        expiringAuctions: 'Se over auksjonene før de utløper (tidligste registrerte utløp: {time})',
        undercutAuctions: 'Se over auksjoner med lavere konkurrerende pris før eventuell ny utlegging',
        passedAuctions: 'Sjekk auksjoner med passert planlagt sluttid ({time}). Det bekrefter ikke at en usolgt vare er returnert.',
        range: 'Anslått {range} min',
        more: 'Flere grunner ({count})',
        about: 'Om rekkefølgen',
        showOthers: 'Vis andre karakterer ({count})',
        hideOthers: 'Skjul andre karakterer ({count})',
        othersToVerify: '{count} av dem må sjekkes først',
    },
});

export type LoginRouteText = ReturnType<typeof loginRouteText.forLocale>;
