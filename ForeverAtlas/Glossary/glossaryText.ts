// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const glossaryText = defineTranslations('en', {
    title: 'Glossary',
    intro: 'What the evidence labels on figures mean. Atlas shows how a value is known, not only the value.',
    helpLabel: 'What does "{term}" mean?',
    close: 'Close',
    openGlossary: 'Open the glossary',
    terms: {
        observed: { name: 'Observed', meaning: 'Seen directly in your imported data or by the addon, at the time shown. It is a reading, not a promise that the value is unchanged.' },
        inferred: { name: 'Inferred', meaning: 'Worked out from other observations rather than seen. An inferred time is the latest the value can have been observed, so it is never shown as fresh.' },
        range: { name: 'Range', meaning: 'A minimum and a maximum instead of one figure, used when the evidence only bounds the value. The true value lies inside the range, not necessarily in the middle.' },
        estimate: { name: 'Estimate', meaning: 'A calculated figure built from observations and stated assumptions. It is not a recorded fact and may be wrong.' },
        unknown: { name: 'Unknown', meaning: 'Nothing has been observed. Atlas leaves it blank rather than guessing, and does not treat it as zero.' },
        fresh: { name: 'Fresh / aging', meaning: 'How recently the value was observed. Fresh is recent; aging is getting old. Age says when it was seen, not whether it still holds.' },
        stale: { name: 'Stale', meaning: 'The observation is old enough that the value may well have changed. Refresh it by importing again before relying on it.' },
        complete: { name: 'Complete', meaning: 'The imported section covered everything it is meant to cover.' },
        partial: { name: 'Partial', meaning: 'Only part of the section was captured, for example a closed window or a skipped tab. Missing parts are unknown, not empty.' },
        confidence: { name: 'Confidence', meaning: 'How much was observed behind a price: the number of priced snapshots and units listed. It does not say how fresh the price is.' },
        fixture: { name: 'Fixture data', meaning: 'Synthetic data built into the application, such as catalog names, vendor prices or a demo market. It is invented and says nothing about the real game.' },
        demo: { name: 'Demo data', meaning: 'The labelled sample workspace. Nothing in it is yours, so it is safe for learning how Atlas works.' },
    },
}, {
    nb: {
        title: 'Ordliste',
        intro: 'Hva evidensmerkene på tall betyr. Atlas viser hvordan en verdi er kjent, ikke bare verdien.',
        helpLabel: 'Hva betyr «{term}»?',
        close: 'Lukk',
        openGlossary: 'Åpne ordlisten',
        terms: {
            observed: { name: 'Observert', meaning: 'Sett direkte i de importerte dataene dine eller av tillegget, på tidspunktet som vises. Det er en avlesning, ikke en garanti for at verdien er uendret.' },
            inferred: { name: 'Utledet', meaning: 'Regnet ut fra andre observasjoner i stedet for å være sett. Et utledet tidspunkt er det seneste verdien kan være observert, så den vises aldri som fersk.' },
            range: { name: 'Spenn', meaning: 'Et minimum og et maksimum i stedet for ett tall, brukt når bevisene bare avgrenser verdien. Den sanne verdien ligger innenfor spennet, ikke nødvendigvis i midten.' },
            estimate: { name: 'Anslag', meaning: 'Et beregnet tall bygget på observasjoner og oppgitte forutsetninger. Det er ikke et registrert faktum og kan være feil.' },
            unknown: { name: 'Ukjent', meaning: 'Ingenting er observert. Atlas lar det stå åpent i stedet for å gjette, og behandler det ikke som null.' },
            fresh: { name: 'Fersk / eldre', meaning: 'Hvor nylig verdien ble observert. Fersk er nylig; eldre begynner å bli gammelt. Alderen sier når den ble sett, ikke om den fortsatt gjelder.' },
            stale: { name: 'Utdatert', meaning: 'Observasjonen er så gammel at verdien godt kan ha endret seg. Importer på nytt før du stoler på den.' },
            complete: { name: 'Fullstendig', meaning: 'Den importerte delen dekket alt den skal dekke.' },
            partial: { name: 'Delvis', meaning: 'Bare deler av seksjonen ble fanget, for eksempel et lukket vindu eller en hoppet over fane. Manglende deler er ukjente, ikke tomme.' },
            confidence: { name: 'Sikkerhet', meaning: 'Hvor mye som er observert bak en pris: antall prisede øyeblikksbilder og enheter i salg. Den sier ikke hvor fersk prisen er.' },
            fixture: { name: 'Syntetiske data', meaning: 'Syntetiske data bygget inn i programmet, som katalognavn, forhandlerpriser eller et demomarked. De er oppdiktet og sier ingenting om det ekte spillet.' },
            demo: { name: 'Demodata', meaning: 'Det merkede eksempelarbeidsområdet. Ingenting i det er ditt, så det er trygt for å lære hvordan Atlas virker.' },
        },
    },
});
