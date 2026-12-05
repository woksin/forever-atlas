// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const hearthText = defineTranslations('en', {
    title: 'Bind location and hearthstone',
    bind: 'Bound in {location}',
    unknownBind: 'Bind location unknown',
    unknownCooldown: 'Hearthstone readiness unknown',
    ready: 'Reported ready',
    elapsed: 'Estimated ready; check in game',
    minutes: 'Likely ready in about {minutes} min',
    range: 'Likely ready in about {range} min',
    reading: 'Read {age} · Unverified on Forever',
    noReading: 'No reading yet. Log in on this character with Forever Atlas enabled.',
}, {
    nb: {
        title: 'Bindested og hjemstein',
        bind: 'Bundet i {location}',
        unknownBind: 'Ukjent bindested',
        unknownCooldown: 'Ukjent om hjemsteinen er klar',
        ready: 'Registrert som klar',
        elapsed: 'Antatt klar; sjekk i spillet',
        minutes: 'Trolig klar om ca. {minutes} min',
        range: 'Trolig klar om ca. {range} min',
        reading: 'Avlest {age} · Ikke verifisert i Forever',
        noReading: 'Ingen avlesning ennå. Logg inn på karakteren med Forever Atlas aktivert.',
    },
});
