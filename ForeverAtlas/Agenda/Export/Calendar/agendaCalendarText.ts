// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const agendaCalendarText = defineTranslations('en', {
    title: 'Export Agenda calendar',
    intro: 'Choose what to include in one calendar file. The file is a local snapshot and does not sync. Entries use generic titles to keep names and private notes out.',
    kinds: {
        reminder: 'Reminders',
        cooldown: 'Cooldown ready times',
        lockout: 'Lockout resets',
        mail: 'Mail expiry',
        block: 'Accepted week layout blocks',
        prep: 'Event prep windows',
    },
    download: 'Download calendar (.ics)',
    loading: 'Waiting for the selected Agenda data…',
    unavailable: 'Some selected Agenda data could not be loaded. Deselect the unavailable kinds to export the rest.',
    empty: 'There are no dated entries for the selected kinds.',
    failed: 'The calendar file could not be downloaded. Try again.',
    summaries: {
        reminder: 'Reminder',
        cooldown: 'Cooldown ready',
        lockout: 'Lockout reset',
        mail: 'Mail expires',
        block: 'Planned play block',
        prep: 'Event prep window',
    },
    reminderSource: 'Reminder set in Agenda · created {age}',
    resetEstimate: 'Estimated from the unverified regional weekly reset rule.',
    mailSource: 'Mailbox snapshot · observed {age}',
    blockSource: 'Accepted week layout · placed {age}',
    prepManual: 'Entered by hand in Agenda · recording age unknown',
    prepObserved: 'Unverified calendar sighting · observed {age}. The sighting shows when the event was active, not when it began.',
}, {
    nb: {
        title: 'Eksporter Agenda-kalender',
        intro: 'Velg hva du vil ta med i én kalenderfil. Filen er et lokalt øyeblikksbilde og synkroniseres ikke. Oppføringene har generelle titler, uten navn eller private notater.',
        kinds: {
            reminder: 'Påminnelser',
            cooldown: 'Klartider for nedkjølinger',
            lockout: 'Nullstilling av instanslåser',
            mail: 'Postutløp',
            block: 'Godkjente blokker i ukeplanen',
            prep: 'Forberedelsesvinduer for arrangementer',
        },
        download: 'Last ned kalender (.ics)',
        loading: 'Venter på valgte Agenda-data …',
        unavailable: 'Noen av de valgte Agenda-dataene kunne ikke lastes inn. Fjern valget for utilgjengelige typer for å eksportere resten.',
        empty: 'Det finnes ingen daterte oppføringer av de valgte typene.',
        failed: 'Kalenderfilen kunne ikke lastes ned. Prøv igjen.',
        summaries: {
            reminder: 'Påminnelse',
            cooldown: 'Nedkjøling klar',
            lockout: 'Instanslås nullstilles',
            mail: 'Post utløper',
            block: 'Planlagt spilleblokk',
            prep: 'Forberedelsesvindu for arrangement',
        },
        reminderSource: 'Påminnelse lagt inn i Agenda · opprettet {age}',
        resetEstimate: 'Anslått fra den ubekreftede regionale regelen for ukentlig nullstilling.',
        mailSource: 'Øyeblikksbilde av postkassen · observert {age}',
        blockSource: 'Godkjent ukeplan · lagt inn {age}',
        prepManual: 'Lagt inn manuelt i Agenda · ukjent registreringstidspunkt',
        prepObserved: 'Ubekreftet kalenderobservasjon · observert {age}. Observasjonen viser når arrangementet var aktivt, ikke når det startet.',
    },
});
