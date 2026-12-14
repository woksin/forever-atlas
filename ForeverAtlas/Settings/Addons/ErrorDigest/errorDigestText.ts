// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const errorDigestText = defineTranslations('en', {
    title: 'Add-on error digest',
    unscanned: 'No scan yet. Run the Connector with addons --send-errors after logging out of the game.',
    missing: 'No error capture add-on found. No BugGrabber error store was available to scan.',
    empty: 'No errors recorded.',
    unavailable: 'The error store could not be read safely. No error counts are available.',
    truncated: 'Only the most recent error records are included. Counts and dates may be incomplete.',
    unknownAddon: 'Unknown add-on',
    unknownVersion: 'Unknown',
    addon: 'Add-on',
    version: 'Installed version',
    firstSeen: 'First seen',
    lastSeen: 'Last seen',
    occurrences: 'Occurrences',
    sample: 'Masked sample',
    stack: 'Masked stack excerpt',
}, {
    nb: {
        title: 'Feiloversikt for tillegg',
        unscanned: 'Ikke skannet ennå. Kjør Connector med addons --send-errors etter at du har logget ut av spillet.',
        missing: 'Fant ikke noe tillegg for feilregistrering. Ingen BugGrabber-feillogg var tilgjengelig for skanning.',
        empty: 'Ingen feil registrert.',
        unavailable: 'Feilloggen kunne ikke leses på en trygg måte. Antall feil er ikke tilgjengelig.',
        truncated: 'Bare de nyeste feiloppføringene er med. Antall og datoer kan være ufullstendige.',
        unknownAddon: 'Ukjent tillegg',
        unknownVersion: 'Ukjent',
        addon: 'Tillegg',
        version: 'Installert versjon',
        firstSeen: 'Først registrert',
        lastSeen: 'Sist registrert',
        occurrences: 'Forekomster',
        sample: 'Anonymisert eksempel',
        stack: 'Anonymisert utdrag av kallstakken',
    },
});
