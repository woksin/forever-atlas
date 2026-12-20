// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const roadmapText = defineTranslations('en', {
    title: 'Roadmap',
    timeline: 'Goal roadmap timeline',
    empty: 'No open goals to show on the roadmap.',
    summary: 'Bars show estimated finish ranges. Diamonds mark deadlines. Arrows point from prerequisites to dependent goals. Estimates do not shift when a prerequisite is late.',
    goal: 'Goal',
    knownPace: 'Estimated finish',
    unknownPace: 'Unknown pace',
    deadline: 'Deadline',
    prerequisite: 'Depends on',
    highlights: 'Highlights',
    none: '—',
    range: '{from}–{to}',
    critical: 'Critical path',
    path: 'Critical path: {goals}',
    noPath: 'No critical path can be estimated without projected finish dates.',
    bottleneck: 'Bottleneck',
    bottleneckOne: 'One open goal depends on {goal}.',
    bottleneckMany: '{count} open goals depend on {goal}.',
    cycle: 'A dependency cycle was found. The critical path and bottleneck cannot be identified until the cycle is resolved.',
}, {
    nb: {
        title: 'Veikart',
        timeline: 'Tidslinje for mål',
        empty: 'Ingen åpne mål å vise i veikartet.',
        summary: 'Stolpene viser når mål anslås å være fullført. Rutene markerer frister. Pilene går fra målene som må fullføres først, til målene som avhenger av dem. Anslagene flyttes ikke hvis et mål som må fullføres først, blir forsinket.',
        goal: 'Mål',
        knownPace: 'Anslått fullføring',
        unknownPace: 'Ukjent tempo',
        deadline: 'Frist',
        prerequisite: 'Avhenger av',
        highlights: 'Fremhevinger',
        none: '—',
        range: '{from}–{to}',
        critical: 'Kritisk sti',
        path: 'Kritisk sti: {goals}',
        noPath: 'Ingen kritisk sti kan beregnes uten anslåtte fullføringsdatoer.',
        bottleneck: 'Flaskehals',
        bottleneckOne: 'Ett åpent mål avhenger av {goal}.',
        bottleneckMany: '{count} åpne mål avhenger av {goal}.',
        cycle: 'Det finnes en sirkel i målavhengighetene. Kritisk sti og flaskehals kan ikke vises før sirkelen er brutt.',
    },
});
