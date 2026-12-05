// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const flightMapsText = defineTranslations('en', {
    title: 'Observed flight paths',
    zone: 'Zone where the map was opened',
    noMaps: 'No flight map readings yet. Open a flight master’s map on each alt to collect one.',
    unknown: 'Unknown · no map opening observed for this zone',
    empty: 'Map reading available, but no discovered node names were captured.',
    reading: 'Map read {age}',
    note: 'Only node names reported by the last observed map are shown. Missing names do not mean a flight path is locked. Unverified on Forever.',
}, {
    nb: {
        title: 'Observerte flyruter',
        zone: 'Sone der kartet ble åpnet',
        noMaps: 'Ingen kartavlesninger ennå. Åpne kartet hos en flymester på hver karakter for å samle inn data.',
        unknown: 'Ukjent · ingen kartåpning observert for denne sonen',
        empty: 'Kartet ble avlest, men ingen navn på oppdagede flypunkter ble registrert.',
        reading: 'Kart avlest {age}',
        note: 'Bare flypunkter fra det sist observerte kartet vises. Manglende navn betyr ikke at en flyrute er låst. Ikke verifisert i Forever.',
    },
});
