// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const hubText = defineTranslations('en', {
    overview: {
        unknown: 'Unknown',
        level: 'Level {level}',
        levelUnknown: 'Level unknown',
        classUnknown: 'Class unknown',
        levelClass: '{level} · {class}',
        build: 'Build: {build}',
        buildLine: '{role} · {stage} · {weights}',
        noBuild: 'none selected',
        gear: 'Gear: {upgrades} · {goals} open goals',
        upgradeSlots: '{count} slots with an upgrade',
        attunements: 'Attunements: {done} of {total} complete',
        reputation: 'Reputation goals: {done} of {total} reached',
        training: 'Training entries meeting requirements: {count}',
        nextSteps: 'Next steps',
        openGear: 'Gear',
        openLeveling: 'Leveling',
        openQuests: 'Quests',
        openTraining: 'Training',
        upcoming: 'Upcoming raid plans',
        openRaids: 'Open raids',
        noRaids: 'No raid plan is scheduled.',
        columns: { content: 'Content', planned: 'Planned', characters: 'Characters', ready: 'Ready', notReady: 'Not ready', undetermined: 'Undetermined' },
    },
}, {
    nb: {
        overview: {
            unknown: 'Ukjent',
            level: 'Nivå {level}',
            levelUnknown: 'Nivå ukjent',
            classUnknown: 'Klasse ukjent',
            levelClass: '{level} · {class}',
            build: 'Build: {build}',
            buildLine: '{role} · {stage} · {weights}',
            noBuild: 'ingen valgt',
            gear: 'Utstyr: {upgrades} · {goals} åpne mål',
            upgradeSlots: '{count} plasser med en oppgradering',
            attunements: 'Attunements: {done} av {total} fullført',
            reputation: 'Omdømmemål: {done} av {total} nådd',
            training: 'Treningsoppføringer som oppfyller kravene: {count}',
            nextSteps: 'Neste steg',
            openGear: 'Utstyr',
            openLeveling: 'Leveling',
            openQuests: 'Oppdrag',
            openTraining: 'Trening',
            upcoming: 'Kommende raidplaner',
            openRaids: 'Åpne raids',
            noRaids: 'Ingen raidplan er satt opp.',
            columns: { content: 'Innhold', planned: 'Planlagt', characters: 'Karakterer', ready: 'Klare', notReady: 'Ikke klare', undetermined: 'Ubestemt' },
        },
    },
});

export type HubText = ReturnType<typeof hubText.forLocale>;
