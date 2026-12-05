// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const deathLogText = defineTranslations('en', {
    timelineTitle: 'Forever Atlas death log',
    unverified: 'Partial log · Forever client unverified. The same death may also appear in the imported journey.',
    retained: '{count} retained Atlas death records',
    noRecords: 'No Atlas death records imported. A missing record does not establish that there were no deaths.',
    importedDeaths: 'Imported journey deaths: {count}',
    cause: 'Cause: {cause}',
    unknownCause: 'Unknown cause',
    level: 'Level {level}',
    unknownLevel: 'Unknown level',
    unknownZone: 'Unknown zone',
    sessionTitle: 'Death log during this session',
    noSessionRecords: 'No Atlas death records in this time window. Capture may be incomplete.',
    sessionNote: 'Partial log · Forever client unverified. Includes the entire start-to-end window, including pauses.',
}, {
    nb: {
        timelineTitle: 'Dødslogg fra Forever Atlas',
        unverified: 'Ufullstendig logg · ikke verifisert i Forever-klienten. Samme dødsfall kan også vises i den importerte reisen.',
        retained: 'Antall lagrede dødsfall fra Atlas: {count}',
        noRecords: 'Ingen dødsfall er importert fra Atlas. En manglende registrering betyr ikke at ingen dødsfall har skjedd.',
        importedDeaths: 'Dødsfall i importert reise: {count}',
        cause: 'Årsak: {cause}',
        unknownCause: 'Ukjent årsak',
        level: 'Nivå {level}',
        unknownLevel: 'Ukjent nivå',
        unknownZone: 'Ukjent sone',
        sessionTitle: 'Dødslogg for denne økten',
        noSessionRecords: 'Ingen dødsfall fra Atlas i dette tidsrommet. Loggen kan være ufullstendig.',
        sessionNote: 'Ufullstendig logg · ikke verifisert i Forever-klienten. Dekker hele tidsrommet fra start til slutt, inkludert pauser.',
    },
});
