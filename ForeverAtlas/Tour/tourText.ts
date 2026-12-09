// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const tourText = defineTranslations('en', {
    offerTitle: 'New to Forever Atlas?',
    offerBody: 'Take a short tour of the demo workspace. It shows how import, Today, Agenda, Inventory and Market present figures with ranges and ages. The demo data is labelled and is not yours.',
    start: 'Start tour',
    notNow: 'Not now',
    dontShowAgain: "Don't show again",
    next: 'Next',
    back: 'Back',
    finish: 'Finish',
    stop: 'Stop tour',
    stepOf: 'Step {current} of {total}',
    dialogLabel: 'Guided tour',
    glossaryLink: 'Open the glossary',
    steps: {
        import: { title: 'Import', body: 'Everything starts from an import of your SavedVariables file or the addon. Each section records what was captured; what was not captured stays unknown.' },
        today: { title: 'Today', body: 'Today suggests what to do next. Look at the completeness and age chips: they show how much evidence is behind each suggestion.' },
        agenda: { title: 'Agenda', body: 'The Agenda lists dated items. A time that was only inferred is the latest it can have been observed, not an exact reading.' },
        inventory: { title: 'Inventory', body: 'Inventory shows what was observed in bags, banks and mail, with the time it was seen. Old observations are marked stale rather than hidden.' },
        market: { title: 'Market', body: 'Prices carry a confidence level and an age. In the demo they are synthetic fixture data and say nothing about a real market.' },
    },
    settings: {
        heading: 'Guided tour and glossary',
        intro: 'A short tour of the demo workspace, and an explanation of the evidence labels used across the app.',
        replay: 'Start the guided tour',
        needsDemo: 'The tour only uses the labelled demo workspace. Select the demo workspace, or load the demo data above, to start it.',
        openGlossary: 'Open the glossary',
    },
}, {
    nb: {
        offerTitle: 'Ny i Forever Atlas?',
        offerBody: 'Ta en kort omvisning i demoarbeidsområdet. Den viser hvordan import, I dag, Agenda, Beholdning og Marked viser tall med spenn og alder. Demodataene er merket og er ikke dine.',
        start: 'Start omvisning',
        notNow: 'Ikke nå',
        dontShowAgain: 'Ikke vis igjen',
        next: 'Neste',
        back: 'Tilbake',
        finish: 'Fullfør',
        stop: 'Avslutt omvisning',
        stepOf: 'Steg {current} av {total}',
        dialogLabel: 'Guidet omvisning',
        glossaryLink: 'Åpne ordlisten',
        steps: {
            import: { title: 'Import', body: 'Alt starter med en import av SavedVariables-filen eller tillegget. Hver seksjon registrerer hva som ble fanget; det som ikke ble fanget, forblir ukjent.' },
            today: { title: 'I dag', body: 'I dag foreslår hva du bør gjøre videre. Se på merkene for fullstendighet og alder: de viser hvor mye bevis som ligger bak hvert forslag.' },
            agenda: { title: 'Agenda', body: 'Agendaen viser daterte punkter. Et tidspunkt som bare er utledet, er det seneste det kan være observert, ikke en nøyaktig avlesning.' },
            inventory: { title: 'Beholdning', body: 'Beholdning viser det som ble observert i vesker, bank og post, med tidspunktet det ble sett. Gamle observasjoner merkes utdatert i stedet for å skjules.' },
            market: { title: 'Marked', body: 'Priser har et sikkerhetsnivå og en alder. I demoen er de syntetiske data og sier ingenting om et ekte marked.' },
        },
        settings: {
            heading: 'Guidet omvisning og ordliste',
            intro: 'En kort omvisning i demoarbeidsområdet og en forklaring av evidensmerkene som brukes i appen.',
            replay: 'Start den guidede omvisningen',
            needsDemo: 'Omvisningen bruker bare det merkede demoarbeidsområdet. Velg demoarbeidsområdet, eller last inn demodata ovenfor, for å starte den.',
            openGlossary: 'Åpne ordlisten',
        },
    },
});
