// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const digestText = defineTranslations('en', {
    title: 'Since your last visit',
    introduction: 'Since {at}. The last visit is saved for this workspace in this browser only.',
    dismiss: 'Dismiss digest',
    loading: 'Checking for changes…',
    unavailable: 'Some sources could not be checked. Other changes may be missing.',
    empty: 'No changes were found in the available data.',
    alerts: 'Alert changes',
    alertAcknowledged: '{at} · Acknowledged: {title}',
    timers: 'Timers and cooldowns',
    timerRow: '{at} · {character} · {label} · {state}',
    ready: 'recorded as ready',
    readyTimePassed: 'scheduled ready time passed; not confirmed in game',
    expiryPassed: 'scheduled expiry passed; not confirmed in game',
    quickNotes: 'In-game notes',
    quickNoteRow: '{character} · Noted in game at {at} — {note}',
    mail: 'Mail expiry',
    mailSoon: '{character} · Earliest known expiry: {at} (inbox observed {observedAt})',
    mailPassed: '{character} · Scheduled expiry passed: {at} (inbox observed {observedAt})',
    mailNote: 'Only dated mail with attachments or money in the last observed inbox is counted. Collection, expiry and returns are not confirmed.',
}, {
    nb: {
        title: 'Siden sist du var innom',
        introduction: 'Siden {at}. Siste besøk lagres for dette arbeidsområdet, bare i denne nettleseren.',
        dismiss: 'Lukk oversikten',
        loading: 'Ser etter endringer …',
        unavailable: 'Noen kilder kunne ikke sjekkes. Andre endringer kan mangle.',
        empty: 'Ingen endringer ble funnet i tilgjengelige data.',
        alerts: 'Varselendringer',
        alertAcknowledged: '{at} · Bekreftet: {title}',
        timers: 'Tidtakere og nedkjøling',
        timerRow: '{at} · {character} · {label} · {state}',
        ready: 'registrert som klar',
        readyTimePassed: 'planlagt klartidspunkt passert; ikke bekreftet i spillet',
        expiryPassed: 'planlagt utløp passert; ikke bekreftet i spillet',
        quickNotes: 'Notater fra spillet',
        quickNoteRow: '{character} · Notert i spillet {at} – {note}',
        mail: 'Postutløp',
        mailSoon: '{character} · Tidligste kjente utløp: {at} (innboksen observert {observedAt})',
        mailPassed: '{character} · Planlagt utløp passert: {at} (innboksen observert {observedAt})',
        mailNote: 'Bare post med utløpstid og vedlegg eller penger i sist observerte innboks telles med. Henting, utløp og retur er ikke bekreftet.',
    },
});

export type DigestText = ReturnType<typeof digestText.forLocale>;
