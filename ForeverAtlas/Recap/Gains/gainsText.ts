// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const gainsText = defineTranslations('en', {
    title: 'Gains between two dates',
    intro: 'Choose two dates to see what changed for each character between your own snapshots. Each figure is the last observation on or before the end of that date; nothing is estimated for dates without an observation.',
    from: 'From date',
    to: 'To date',
    invalid: 'Choose two valid dates, the first earlier than the second.',
    empty: 'No characters to compare yet.',
    notObserved: 'Not observed on that date',
    noChange: 'Cannot be compared',
    tableLabel: 'Observed changes for {name}',
    section: 'Section',
    onDate: 'On {date}',
    change: 'Change',
    level: 'Level',
    gold: 'Gold',
    reputation: 'Reputation',
    faction: 'Faction {id}',
    reputationNone: 'No reputation change observed',
    note: 'Profession skill and collected items keep no dated history, so they are not compared.',
}, {
    nb: {
        title: 'Gevinster mellom to datoer',
        intro: 'Velg to datoer for å se hva som endret seg for hver karakter mellom dine egne øyeblikksbilder. Hvert tall er siste observasjon på eller før slutten av datoen; ingenting anslås for datoer uten observasjon.',
        from: 'Fra dato',
        to: 'Til dato',
        invalid: 'Velg to gyldige datoer der den første er før den andre.',
        empty: 'Ingen karakterer å sammenligne ennå.',
        notObserved: 'Ikke observert på den datoen',
        noChange: 'Kan ikke sammenlignes',
        tableLabel: 'Observerte endringer for {name}',
        section: 'Seksjon',
        onDate: 'Den {date}',
        change: 'Endring',
        level: 'Nivå',
        gold: 'Gull',
        reputation: 'Ryktet',
        faction: 'Fraksjon {id}',
        reputationNone: 'Ingen endring i ryktet observert',
        note: 'Yrkesferdighet og samlede gjenstander har ingen datert historikk og sammenlignes derfor ikke.',
    },
});
