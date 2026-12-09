// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const realmClockText = defineTranslations('en', {
    title: 'Realm clock',
    headerTime: '{realm} ≈{time}',
    headerUnknown: 'Realm time unknown',
    observed: '{realm} · about {time} realm time · {offset} from your clock · observed {age}',
    unobserved: 'No realm offset has been observed. Export with the Forever Atlas addon and import the reading before converting.',
    realm: 'Realm',
    realmAndRegion: '{realm} ({region})',
    converter: 'At my time',
    input: 'Time on the realm',
    example: 'Paste a time like “20:00 server”. This estimates the next occurrence, assuming the last observed realm offset still holds.',
    invalid: 'Enter a 24-hour time like “20:00 server”.',
    converted: 'At your time: {when} ({zone})',
    daylightSaving: 'Your local clock changes before or at this time. The result uses the local offset at the converted instant. Verify the realm offset in game as it may change independently.',
}, {
    nb: {
        title: 'Servertid',
        headerTime: '{realm} ≈{time}',
        headerUnknown: 'Ukjent servertid',
        observed: '{realm} · ca. {time} servertid · {offset} fra din klokke · observert {age}',
        unobserved: 'Ingen tidsforskjell er observert. Eksporter med Forever Atlas-tillegget og importer målingen før du konverterer.',
        realm: 'Server',
        realmAndRegion: '{realm} ({region})',
        converter: 'I min tid',
        input: 'Tid på serveren',
        example: 'Lim inn en tid som «20:00 server». Neste forekomst anslås under forutsetning av at sist observerte tidsforskjell fortsatt gjelder.',
        invalid: 'Skriv et klokkeslett i 24-timersformat, for eksempel «20:00 server».',
        converted: 'I din tid: {when} ({zone})',
        daylightSaving: 'Din lokale klokke stilles før eller på dette tidspunktet. Resultatet bruker den lokale tidsforskjellen på det beregnede tidspunktet. Sjekk servertiden i spillet, siden den kan endres uavhengig av din klokke.',
    },
});
