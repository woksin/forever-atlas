// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const settingDriftText = defineTranslations('en', {
    title: 'Key bindings and client settings',
    caveat: 'Forever file names and contents are unverified. Only entries observed in both files are compared. Nothing changes your game files.',
    unscanned: 'No scan yet. Configure character mappings and run Connector settings --send-drift after logging out of the game.',
    noMain: 'Assign the Main role to a character to compare your alts.',
    noPair: 'Scan at least one assigned main and one alt to compare them.',
    noDrift: 'No differences among entries observed on both characters.',
    unavailable: 'An unavailable cache on either character prevents comparison for that file.',
    comparison: 'Compare alt with main',
    entry: 'Binding or setting', alt: 'Alt value and file age', main: 'Main value and file age',
    bindings: 'Binding', settings: 'Setting',
}, {
    nb: {
        title: 'Tastebindinger og klientinnstillinger',
        caveat: 'Filnavn og innhold for Forever er ikke bekreftet. Bare oppføringer som finnes i begge filene, sammenlignes. Ingen spillfiler endres.',
        unscanned: 'Ikke skannet ennå. Koble figurene til hver sin mappe og kjør Connector settings --send-drift etter at du har logget ut av spillet.',
        noMain: 'Gi en figur rollen Hovedfigur for å sammenligne de andre figurene dine.',
        noPair: 'Skann minst én hovedfigur og én annen figur for å sammenligne dem.',
        noDrift: 'Ingen forskjeller blant oppføringene som er avlest for begge figurene.',
        unavailable: 'Hvis en fil er utilgjengelig for én av figurene, kan den ikke sammenlignes.',
        comparison: 'Sammenlign en annen figur med hovedfiguren',
        entry: 'Binding eller innstilling', alt: 'Annen figur: verdi og filens alder', main: 'Hovedfigur: verdi og filens alder',
        bindings: 'Binding', settings: 'Innstilling',
    },
});
