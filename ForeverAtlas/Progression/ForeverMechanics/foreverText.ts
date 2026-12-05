// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const foreverText = defineTranslations('en', {
    reading: {
        stale: 'Stale',
        unknownSource: 'Unknown source',
        captureUnknown: 'Capture time unknown',
        partial: 'Partial evidence',
        line: '{source} · {when} · {partial}',
        notObserved: 'Not observed',
    },
    challenges: {
        tableLabel: 'Legacy challenge observations',
        table: 'Legacy challenges',
        challenge: 'Challenge',
        completion: 'Character completion',
        rewardPoints: 'Reward points',
        achievement: 'Achievement #{id}',
        unknown: 'Unknown',
        complete: 'Complete',
        notComplete: 'Not complete',
        summary: '{records} challenge records · {complete} reported complete',
    },
    books: {
        summary: '{count} completed book quests observed. Unlisted books are unknown.',
        questIds: 'Quest IDs: {ids}',
    },
    readings: {
        legacyPoints: 'Legacy points',
        pool: 'Account spendable pool: {pool} · Spent on this character: {spent}',
        unknown: 'Unknown',
        wellRested: 'Well Rested',
        rank: 'Rank {rank}',
        legacyChallenges: 'Legacy challenges',
        libraryBooks: 'Library books',
        viewEvidence: 'View evidence in Progression',
    },
    panel: {
        title: 'Forever progression',
        empty: 'No Forever progression has been observed for this character.',
    },
}, {
    nb: {
        reading: {
            stale: 'Utdatert',
            unknownSource: 'Ukjent kilde',
            captureUnknown: 'Registreringstidspunkt ukjent',
            partial: 'Delvis dokumentasjon',
            line: '{source} · {when} · {partial}',
            notObserved: 'Ikke observert',
        },
        challenges: {
            tableLabel: 'Observasjoner av Legacy-utfordringer',
            table: 'Legacy-utfordringer',
            challenge: 'Utfordring',
            completion: 'Karakterens fullføring',
            rewardPoints: 'Belønningspoeng',
            achievement: 'Achievement #{id}',
            unknown: 'Ukjent',
            complete: 'Fullført',
            notComplete: 'Ikke fullført',
            summary: '{records} utfordringsposter · {complete} rapportert fullført',
        },
        books: {
            summary: '{count} fullførte bokoppdrag observert. Bøker som ikke står i listen, er ukjente.',
            questIds: 'Oppdrags-ID-er: {ids}',
        },
        readings: {
            legacyPoints: 'Legacy-poeng',
            pool: 'Kontoens disponible pott: {pool} · Brukt på denne karakteren: {spent}',
            unknown: 'Ukjent',
            wellRested: 'Well Rested',
            rank: 'Rangering {rank}',
            legacyChallenges: 'Legacy-utfordringer',
            libraryBooks: 'Bibliotekbøker',
            viewEvidence: 'Se dokumentasjonen i Progresjon',
        },
        panel: {
            title: 'Forever-progresjon',
            empty: 'Ingen Forever-progresjon er observert for denne karakteren.',
        },
    },
});

export type ForeverText = ReturnType<typeof foreverText.forLocale>;
