// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const reputationText = defineTranslations('en', {
    observed: {
        title: 'Client-observed standings',
        note: 'Only non-header factions visible in the last client observation are shown.',
        faction: 'Faction {id}',
        unnamed: 'Unnamed faction',
        line: '{name} · {standing}',
    },
    tab: {
        notFound: 'Character not found.',
        title: 'Reputation',
        observedAt: 'Observed {when}',
        never: 'never',
        notObserved: 'Standing not observed',
        of: ' / {max}',
        goal: 'Goal: {standing}',
        reached: ' (reached)',
        remaining: '{amount} reputation to go (estimate from catalog spans)',
        remainingUnknown: 'Remaining reputation unknown.',
        repeatable: 'repeatable',
        once: 'once',
        source: '{description} · {evidence} · {frequency}',
        perCompletion: ' · {amount} per completion',
        amountUnknown: ' · amount unknown',
        completions: ' · about {count} completions',
        minutes: ' · about {minutes} min (estimate)',
        notUsable: ' · no longer usable at this standing',
        note: ' — {note}',
        noSources: 'No reputation source is known for this faction.',
        target: 'Target',
        changeGoal: 'Change goal',
        setGoal: 'Set goal',
        closeGoal: 'Close goal',
    },
}, {
    nb: {
        observed: {
            title: 'Standing observert i klienten',
            note: 'Bare fraksjoner uten overskrift som var synlige i siste klientobservasjon, vises.',
            faction: 'Fraksjon {id}',
            unnamed: 'Fraksjon uten navn',
            line: '{name} · {standing}',
        },
        tab: {
            notFound: 'Fant ikke karakteren.',
            title: 'Omdømme',
            observedAt: 'Observert {when}',
            never: 'aldri',
            notObserved: 'Standing ikke observert',
            of: ' / {max}',
            goal: 'Mål: {standing}',
            reached: ' (nådd)',
            remaining: '{amount} omdømme igjen (estimat fra katalogens intervaller)',
            remainingUnknown: 'Gjenstående omdømme er ukjent.',
            repeatable: 'kan gjentas',
            once: 'én gang',
            source: '{description} · {evidence} · {frequency}',
            perCompletion: ' · {amount} per fullføring',
            amountUnknown: ' · mengde ukjent',
            completions: ' · omtrent {count} fullføringer',
            minutes: ' · omtrent {minutes} min (estimat)',
            notUsable: ' · kan ikke lenger brukes på denne standingen',
            note: ' — {note}',
            noSources: 'Ingen omdømmekilde er kjent for denne fraksjonen.',
            target: 'Mål',
            changeGoal: 'Endre mål',
            setGoal: 'Sett mål',
            closeGoal: 'Avslutt mål',
        },
    },
});

export type ReputationText = ReturnType<typeof reputationText.forLocale>;
