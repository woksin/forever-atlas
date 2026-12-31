// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const unnamedItemsText = defineTranslations('en', {
    title: 'Unnamed items',
    itemId: 'Item ID',
    unknown: 'Name unknown',
    hint: 'Hover over it or open it in game once so the addon can record its name. Then import again.',
    location: 'Where held or seen',
    count: 'Recorded count',
    countNote: 'Counts include holdings and farm loot, not just what you own now. Each imported loot award link counts once per character because it has no stack size.',
    farmLoot: 'Farm session loot',
    lootAward: 'Imported loot award',
    empty: 'No unnamed items in holdings, farm loot or imported loot awards.',
    copy: 'Copy IDs',
    copied: 'Copied one ID per line.',
    copyFailed: 'Could not copy item IDs to the clipboard.',
}, {
    nb: {
        title: 'Gjenstander uten navn',
        itemId: 'Gjenstands-ID',
        unknown: 'Ukjent navn',
        hint: 'Hold musepekeren over gjenstanden eller åpne den i spillet én gang, slik at tillegget kan registrere navnet. Importer deretter på nytt.',
        location: 'Hvor den ligger eller er sett',
        count: 'Registrert antall',
        countNote: 'Antallet inkluderer beholdning og bytte fra farmøkter, ikke bare det du eier nå. Hver importerte byttelenke teller én gang per karakter fordi den ikke oppgir stabelstørrelse.',
        farmLoot: 'Bytte fra farmøkt',
        lootAward: 'Importert tildelt bytte',
        empty: 'Ingen gjenstander uten navn i beholdningen, bytte fra farmøkter eller importert tildelt bytte.',
        copy: 'Kopier ID-er',
        copied: 'Kopierte én ID per linje.',
        copyFailed: 'Kunne ikke kopiere gjenstands-ID-ene til utklippstavlen.',
    },
});
