// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const degradedModeText = defineTranslations('en', {
    offline: 'The browser is offline',
    outage: 'A market source did not refresh',
    local: 'Works from local data while the local app is reachable: roster, Agenda, goals, notes, inventory, and ledger.',
    cached: 'Older evidence: Market and price-based estimates can show the last stored observations, not live prices.',
    offlineAdvice: 'Verify any price-based advice still visible in Today or Advisor before acting.',
    outageAdvice: 'Today omits advice based on a failing feed. Verify any price-dependent advice already shown in Today or Advisor.',
    unavailableOffline: 'Unavailable offline: live market refresh. Cloud Advisor replies may also fail. If the local app cannot be reached, only data already loaded in this tab may still be visible.',
    unavailable: 'Unavailable: live refresh for the affected feeds below.',
    noEvidence: 'No stored evidence for this feed.',
    nextRetry: 'Next automatic retry: {time}',
    retryDue: 'Automatic retry is due; waiting for the local app to finish an attempt.',
    manualOnly: 'Not queued for automatic retry. Check the source status before trying again.',
    manualAvailableAt: 'Manual retry available at {time}.',
    retry: 'Retry refresh',
    sources: 'Market sources',
}, {
    nb: {
        offline: 'Nettleseren er frakoblet',
        outage: 'En markedskilde ble ikke oppdatert',
        local: 'Fungerer med lokale data så lenge den lokale appen er tilgjengelig: karakterregister, agenda, mål, notater, inventar og regnskap.',
        cached: 'Eldre datagrunnlag: Markedet og prisbaserte anslag kan vise de sist lagrede observasjonene, ikke sanntidspriser.',
        offlineAdvice: 'Kontroller eventuelle prisbaserte råd som fortsatt vises i I dag eller Rådgiver før du handler.',
        outageAdvice: 'I dag utelater råd som bygger på en kilde som feiler. Kontroller prisbaserte råd som allerede vises i I dag eller Rådgiver.',
        unavailableOffline: 'Utilgjengelig uten nett: direkte markedsoppdatering. Svar fra skybasert rådgiver kan også utebli. Hvis den lokale appen ikke kan nås, kan bare data som allerede er lastet i fanen, fortsatt vises.',
        unavailable: 'Utilgjengelig: direkte oppdatering av de berørte kildene nedenfor.',
        noEvidence: 'Ingen lagrede observasjoner for denne kilden.',
        nextRetry: 'Neste automatiske forsøk: {time}',
        retryDue: 'Det er tid for et automatisk forsøk. Venter på at den lokale appen fullfører forsøket.',
        manualOnly: 'Ikke lagt i kø for automatisk forsøk. Kontroller kildestatus før du prøver igjen.',
        manualAvailableAt: 'Du kan prøve manuelt fra {time}.',
        retry: 'Prøv oppdateringen igjen',
        sources: 'Markedskilder',
    },
});
