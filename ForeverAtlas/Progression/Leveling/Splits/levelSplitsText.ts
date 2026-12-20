// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const levelSplitsText = defineTranslations('en', {
    tabGroup: 'Leveling views',
    tab: 'Splits',
    title: 'Level splits',
    level: 'Level',
    best: 'Best',
    sumOfBest: 'Sum of best',
    unknownFrom: 'Unknown from level {level}',
    possibleSaving: 'Possible saving',
    legend: 'Based on retained observations. Italic times are estimates and may count towards best times and totals. Time on a current level is shown so far and is not compared.',
    noTimeline: 'No level splits to compare yet. Early levels may be missing because the addon starts recording when you install it. Timelines with only estimated splits are not included.',
    estimate: '{time} (estimate)',
    seconds: '{seconds}s',
    slower: '+{time}',
    matchesBest: '{time} (matches best)',
}, {
    nb: {
        tabGroup: 'Visninger for nivåøkning',
        tab: 'Nivåtider',
        title: 'Tid per nivå',
        level: 'Nivå',
        best: 'Beste',
        sumOfBest: 'Sum av beste tider',
        unknownFrom: 'Ukjent fra nivå {level}',
        possibleSaving: 'Mulig tidsbesparelse',
        legend: 'Basert på beholdte observasjoner. Tider i kursiv er estimater og kan telle med i beste tider og summer. På nåværende nivå vises tiden så langt uten sammenligning.',
        noTimeline: 'Ingen nivåtider å sammenligne ennå. Tidlige nivåer kan mangle fordi tillegget begynner å registrere når du installerer det. Tidslinjer med bare estimerte nivåtider er ikke med.',
        estimate: '{time} (estimat)',
        seconds: '{seconds}s',
        slower: '+{time}',
        matchesBest: '{time} (lik beste tid)',
    },
});
