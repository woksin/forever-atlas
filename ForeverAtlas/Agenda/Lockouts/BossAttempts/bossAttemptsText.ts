// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const bossAttemptsText = defineTranslations('en', {
    title: 'Own boss attempts',
    note: 'Saved totals, not individual fights or evidence of attendance. Boss and difficulty identifiers come from the addon. Candidate layouts are unverified until consented samples are available.',
    character: 'Character for boss attempts',
    notObserved: 'Not observed',
    fileAge: 'File last saved: {when} ({age})',
    instance: 'Instance',
    boss: 'Boss',
    difficulty: 'Difficulty',
    kills: 'Kills',
    wipes: 'Wipes',
    best: 'Best time',
    last: 'Last time',
    seconds: '{value} s',
}, {
    nb: {
        title: 'Egne bossforsøk',
        note: 'Lagrede summer, ikke enkeltkamper eller bevis på oppmøte. Identifikatorer for bosser og vanskelighetsgrader kommer fra tillegget. De antatte formatene er ubekreftet inntil vi har eksempler med samtykke.',
        character: 'Karakter for bossforsøk',
        notObserved: 'Ikke observert',
        fileAge: 'Fil sist lagret: {when} ({age})',
        instance: 'Instans',
        boss: 'Boss',
        difficulty: 'Vanskelighetsgrad',
        kills: 'Seire',
        wipes: 'Nederlag',
        best: 'Beste tid',
        last: 'Siste tid',
        seconds: '{value} s',
    },
});
