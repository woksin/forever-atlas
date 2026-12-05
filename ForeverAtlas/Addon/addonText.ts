// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

/** Copy shared by the addon export forms and the file download. Feature and dataset names passed by callers stay as given. */
export const addonText = defineTranslations('en', {
    form: {
        importFirst: 'Import a character from Forever Atlas SavedVariables first.',
        character: 'Character',
        characterKey: 'Local addon character key',
        characterKeyHelp: 'Use the exact key under ForeverAtlasDB.characters in your local SavedVariables file, not the character name.',
        preparing: 'Preparing JSON…',
    },
    download: {
        notAuthorized: 'You are not authorized to export {dataset}.',
        couldNotExport: '{feature} could not export {dataset} (HTTP {status}).',
        notJson: '{feature} did not return a {dataset} JSON file.',
        notJsonVowel: '{feature} did not return an {dataset} JSON file.',
        emptyFile: '{feature} returned an empty {dataset} file.',
    },
    targets: {
        title: 'Addon targets export',
        description: 'Download restock targets and recorded attempts at open drop targets, and item IDs on the wanted list for one imported character. Any drop chance is your estimate. Keep the file private. Run Connector write-targets --from targets.json, then reload the game manually.',
        download: 'Send to addon',
        failure: 'Could not download targets. Check that the local app is running and try again.',
        refused: 'The export was refused. Check the character and local addon key.',
    },
}, {
    nb: {
        form: {
            importFirst: 'Importer først en karakter fra Forever Atlas SavedVariables.',
            character: 'Karakter',
            characterKey: 'Lokal addonnøkkel for karakteren',
            characterKeyHelp: 'Bruk den nøyaktige nøkkelen under ForeverAtlasDB.characters i din lokale SavedVariables-fil, ikke karakternavnet.',
            preparing: 'Forbereder JSON …',
        },
        download: {
            notAuthorized: 'Du har ikke tilgang til å eksportere {dataset}.',
            couldNotExport: '{feature} kunne ikke eksportere {dataset} (HTTP {status}).',
            notJson: '{feature} returnerte ikke en JSON-fil for {dataset}.',
            notJsonVowel: '{feature} returnerte ikke en JSON-fil for {dataset}.',
            emptyFile: '{feature} returnerte en tom fil for {dataset}.',
        },
        targets: {
            title: 'Eksport av addonmål',
            description: 'Last ned påfyllsmål, registrerte forsøk på åpne dropp-mål og gjenstands-ID-er på ønskelisten for én importert karakter. Enhver droppsjanse er ditt eget anslag. Hold filen privat. Kjør Connector write-targets --from targets.json, og last deretter spillet på nytt manuelt.',
            download: 'Send til addon',
            failure: 'Kunne ikke laste ned mål. Sjekk at den lokale appen kjører, og prøv igjen.',
            refused: 'Eksporten ble avvist. Sjekk karakteren og den lokale addonnøkkelen.',
        },
    },
});
