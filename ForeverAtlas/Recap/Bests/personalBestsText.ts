// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const personalBestsText = defineTranslations('en', {
    title: 'Personal bests',
    demo: 'Demo data',
    newRecord: 'New since your last Recap visit',
    empty: 'No record observed yet.',
    farm: 'Best farming session',
    farmSource: 'Farming sessions',
    rate: '{gold} per hour',
    sale: 'Largest single sale',
    saleSource: 'Realized ledger entries',
    level: 'Fastest observed level',
    levelSource: 'Level {level}',
    namedLevel: '{character}: level {level}',
    duration: '{hours} h {minutes} min {seconds} sec played',
    week: 'Best week for net gold',
}, {
    nb: {
        title: 'Personlige rekorder',
        demo: 'Demodata',
        newRecord: 'Ny siden forrige besøk i Tilbakeblikk',
        empty: 'Ingen rekord er observert ennå.',
        farm: 'Beste farmøkt',
        farmSource: 'Farmøkter',
        rate: '{gold} per time',
        sale: 'Største enkeltsalg',
        saleSource: 'Realiserte poster i regnskapet',
        level: 'Raskeste observerte nivå',
        levelSource: 'Nivå {level}',
        namedLevel: '{character}: nivå {level}',
        duration: '{hours} t {minutes} min {seconds} sek spilt',
        week: 'Beste uke for netto gull',
    },
});
