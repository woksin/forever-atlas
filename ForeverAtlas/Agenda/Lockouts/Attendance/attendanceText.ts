// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const attendanceText = defineTranslations('en', {
    title: 'Own raid attendance',
    note: 'Only entries and saved raid lockouts seen by the Forever Atlas addon for this character are shown. Captures can be incomplete and do not confirm boss kills or missed raids.',
    unavailable: 'Raid attendance is unavailable for this character.',
    noSchedule: 'No weekly reset schedule is available for this character’s region.',
    schedule: 'Weeks use the character’s current region and unverified reset times. Dates and times are shown in your local time.',
    gaps: 'Weeks not observed in this view: {count}',
    week: 'Reset week',
    observations: 'Raid observations',
    range: '{start} – {end}',
    notObserved: 'Not observed',
    noRaidSeen: 'Captured; no raid observed',
    lastCapture: 'Latest capture: {time}',
    raidId: 'Raid {id}',
    unknownRaid: 'Raid name unknown',
    difficultyId: 'Difficulty {id}',
    entered: 'Entry observed: {time}',
    lockout: 'Lockout observed: {time}',
    newer: 'Newer weeks',
    older: 'Older weeks',
}, {
    nb: {
        title: 'Egen raidhistorikk',
        note: 'Bare innganger og raidlåser som Forever Atlas-tillegget har registrert for denne karakteren, vises. Registreringene kan være ufullstendige og bekrefter verken beseirede bosser eller uteblivelse fra raid.',
        unavailable: 'Raidhistorikk er ikke tilgjengelig for denne karakteren.',
        noSchedule: 'Det finnes ingen plan for ukentlig nullstilling i karakterens region.',
        schedule: 'Ukene følger karakterens nåværende region og ubekreftede nullstillingstider. Datoer og klokkeslett vises i din lokale tid.',
        gaps: 'Uker uten observasjoner i denne visningen: {count}',
        week: 'Nullstillingsuke',
        observations: 'Raidobservasjoner',
        range: '{start} – {end}',
        notObserved: 'Ikke observert',
        noRaidSeen: 'Registrering finnes, men ingen raid er observert',
        lastCapture: 'Siste registrering: {time}',
        raidId: 'Raid {id}',
        unknownRaid: 'Ukjent raidnavn',
        difficultyId: 'Vanskelighetsgrad {id}',
        entered: 'Inngang observert: {time}',
        lockout: 'Raidlås observert: {time}',
        newer: 'Nyere uker',
        older: 'Eldre uker',
    },
});
