// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const listingCapText = defineTranslations('en', {
    label: 'Live listing cap for {item}',
    unset: 'No cap',
    count: 'Observed live across your characters: {live} / {cap}',
    counting: 'Reading observed live listings…',
    unavailable: 'Observed live count unavailable. Check in game before posting.',
    holdBack: 'Over cap, hold back',
    notSaved: 'The cap changes could not be saved in this browser.',
}, {
    nb: {
        label: 'Grense for aktive auksjoner for {item}',
        unset: 'Ingen grense',
        count: 'Observert aktive på tvers av karakterene dine: {live} / {cap}',
        counting: 'Leser observerte aktive auksjoner…',
        unavailable: 'Antall observerte aktive auksjoner er utilgjengelig. Sjekk i spillet før du legger ut.',
        holdBack: 'Over grensen, vent med å legge ut',
        notSaved: 'Endringene i grensen kunne ikke lagres i denne nettleseren.',
    },
});
