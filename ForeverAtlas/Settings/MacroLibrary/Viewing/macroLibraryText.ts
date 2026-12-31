// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const macroLibraryText = defineTranslations('en', {
    title: 'Macro library',
    caveat: 'Forever’s macro cache format is unverified. Macro text is private and travels with your workspace backups. Your game files are not changed.',
    unscanned: 'No scan yet. Configure macro sources and run Connector macros --send-library after logging out of the game.',
    account: 'Account {id}',
    character: 'Character {id}',
    unreadable: 'This macro cache could not be read. It may be missing, too large, or in an unsupported format.',
    noMacros: 'This cache has no macros.',
    name: 'Name', icon: 'Icon', length: 'Body length', change: 'Change', body: 'Macro text',
    added: 'Added since {date}', changed: 'Changed since {date}', removed: 'Removed since {date}',
}, {
    nb: {
        title: 'Makrobibliotek',
        caveat: 'Makroformatet i Forever er ikke bekreftet. Makrotekst er privat og følger med i sikkerhetskopier av arbeidsområdet. Spillfilene dine endres ikke.',
        unscanned: 'Ikke skannet ennå. Konfigurer makrokildene og kjør Connector macros --send-library etter at du har logget ut av spillet.',
        account: 'Konto {id}',
        character: 'Karakter {id}',
        unreadable: 'Makrofilen kunne ikke leses. Den kan mangle, være for stor eller ha et format som ikke støttes.',
        noMacros: 'Denne filen inneholder ingen makroer.',
        name: 'Navn', icon: 'Ikon', length: 'Tekstlengde', change: 'Endring', body: 'Makrotekst',
        added: 'Lagt til siden {date}', changed: 'Endret siden {date}', removed: 'Fjernet siden {date}',
    },
});
