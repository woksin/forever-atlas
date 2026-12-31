// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const loadoutText = defineTranslations('en', {
    title: 'Character add-on load-out',
    unscanned: 'No scan yet. Configure character mappings and run Connector addons --send-loadout after logging out of the game.',
    caveat: 'Forever add-on list format unverified. Reading only: nothing here changes any game files.',
    noAddons: 'No add-ons reported for the current roster.',
    addon: 'Add-on', version: 'Version and TOC age', preference: 'Workspace preference',
    listUnavailable: 'Add-on list unavailable', malformed: 'Skipped lines:', main: 'Main',
    enabled: 'Enabled', disabled: 'Disabled', notInstalled: 'Not installed', unknown: 'Unknown',
    missingFromAlt: 'Main uses this', unwantedOnAlt: 'Enabled but not wanted', adapterDisabled: 'SavedVariables adapter disabled',
    mark: 'Mark not wanted', clear: 'Clear not wanted', updateFailed: 'The not wanted mark could not be saved.',
}, {
    nb: {
        title: 'Addons per karakter',
        unscanned: 'Ikke skannet ennå. Koble karakterene til hver sin fil og kjør Connector addons --send-loadout etter at du har logget ut av spillet.',
        caveat: 'Formatet på addon-listen i Forever er ikke bekreftet. Dette er kun en avlesning og endrer ingen spillfiler.',
        noAddons: 'Ingen addons rapportert for de gjeldende karakterene.',
        addon: 'Addon', version: 'Versjon og alder på TOC', preference: 'Arbeidsområdets innstilling',
        listUnavailable: 'Addon-listen er utilgjengelig', malformed: 'Hoppet over linjer:', main: 'Hovedkarakter',
        enabled: 'Aktivert', disabled: 'Deaktivert', notInstalled: 'Ikke installert', unknown: 'Ukjent',
        missingFromAlt: 'Hovedkarakteren bruker denne', unwantedOnAlt: 'Aktivert, men ikke ønsket', adapterDisabled: 'SavedVariables-adapteren er deaktivert',
        mark: 'Merk som uønsket', clear: 'Fjern uønsket-merket', updateFailed: 'Kunne ikke lagre uønsket-merket.',
    },
});
