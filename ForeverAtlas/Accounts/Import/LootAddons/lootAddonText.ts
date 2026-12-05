// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const lootAddonText = defineTranslations('en', {
    title: 'Import raid loot',
    help: 'Choose a Gargul or RCLootCouncil Classic SavedVariables file. Only recipients with a name and realm matching a known character in this workspace are included. These layouts are unverified against live files.',
    adapter: 'Loot addon',
    choose: 'Choose SavedVariables file',
    tooLarge: 'Choose a file no larger than 12 MiB.',
    unreadable: 'The file could not be read as UTF-8.',
    previewFailed: 'Could not preview the loot file.',
    preview: 'Assumed layout: {version} · {bytes} bytes',
    counts: '{name}: {awards} awards, {reserves} soft reserves',
    retention: 'Keeps up to 250 awards and 100 soft reserves per character, newest dated entries first.',
    noMatches: 'No loot or soft reserves matched a character’s name and realm.',
    confirm: 'Import matching entries',
    importFailed: 'Could not import the loot file.',
    accepted: 'Loot import accepted.',
    received: 'Loot received',
    evidenceOnly: 'An import shows past awards, not what the character holds now.',
    reserves: 'Imported soft reserves',
    empty: 'No loot history imported for this character.',
    historyLink: 'Received before',
}, {
    nb: {
        title: 'Importer raidbytte',
        help: 'Velg en SavedVariables-fil fra Gargul eller RCLootCouncil Classic. Bare mottakere med navn og server som samsvarer med en kjent karakter i dette arbeidsområdet, tas med. Formatene er ikke verifisert mot faktiske filer.',
        adapter: 'Byttetillegg',
        choose: 'Velg SavedVariables-fil',
        tooLarge: 'Velg en fil som ikke er større enn 12 MiB.',
        unreadable: 'Filen kunne ikke leses som UTF-8.',
        previewFailed: 'Kunne ikke forhåndsvise filen.',
        preview: 'Antatt format: {version} · {bytes} byte',
        counts: '{name}: {awards} tildelinger, {reserves} soft reserves',
        retention: 'Beholder opptil 250 tildelinger og 100 soft reserves per karakter, med nyeste daterte oppføringer først.',
        noMatches: 'Ingen tildelinger eller soft reserves samsvarte med en karakters navn og server.',
        confirm: 'Importer samsvarende oppføringer',
        importFailed: 'Kunne ikke importere filen.',
        accepted: 'Importen er godtatt.',
        received: 'Mottatt bytte',
        evidenceOnly: 'Importen viser tidligere tildelinger, ikke hva karakteren har nå.',
        reserves: 'Importerte soft reserves',
        empty: 'Ingen byttehistorikk importert for denne karakteren.',
        historyLink: 'Mottatt tidligere',
    },
});
