// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const levelingEtaText = defineTranslations('en', {
    title: 'Leveling ETA',
    noCharacter: 'Character not found.',
    noLevel: 'Not enough evidence: no current level observed.',
    cap: 'Forever level cap: {level}',
    capReached: 'Forever level cap reached (level {level}).',
    target: 'Target level',
    defaultTarget: 'No verified cap for this character. Leave blank to estimate the next level.',
    invalidTarget: 'Enter a whole level above {level}.',
    estimate: 'From level {current} to level {target}',
    played: 'Played time',
    calendar: 'Calendar time (including breaks)',
    playedSample: '{count} completed levels sampled from /played snapshots.',
    calendarSample: '{count} completed levels sampled from Forever Atlas or AutoBiographer level-up moments.',
    insufficient: 'Not enough evidence. At least two timed level-ups are needed.',
    range: '{low}–{high} (median {middle})',
    underMinute: 'Under 1 minute',
    method: 'Projects the pace of up to five recent completed levels. Assumes a similar pace and treats the current level as a full level; progress within it is not deducted.',
}, {
    nb: {
        title: 'Anslått tid til målnivå',
        noCharacter: 'Fant ikke figuren.',
        noLevel: 'Ikke nok data: nåværende nivå er ikke observert.',
        cap: 'Maksnivå i Forever: {level}',
        capReached: 'Maksnivået i Forever er nådd (nivå {level}).',
        target: 'Målnivå',
        defaultTarget: 'Ingen bekreftet nivågrense for denne figuren. La feltet stå tomt for å anslå tiden til neste nivå.',
        invalidTarget: 'Skriv inn et heltall over nivå {level}.',
        estimate: 'Fra nivå {current} til nivå {target}',
        played: 'Spilletid',
        calendar: 'Kalendertid (inkludert pauser)',
        playedSample: '{count} fullførte nivåer målt med /played-registreringer.',
        calendarSample: '{count} fullførte nivåer målt fra nivåopprykk i Forever Atlas eller AutoBiographer.',
        insufficient: 'Ikke nok data. Minst to nivåopprykk med målt varighet kreves.',
        range: '{low}–{high} (median {middle})',
        underMinute: 'Under 1 minutt',
        method: 'Anslaget bruker tempoet fra opptil fem nylig fullførte nivåer. Det forutsetter lignende tempo og regner nåværende nivå som et helt nivå, uten å trekke fra fremgang på nivået.',
    },
});
