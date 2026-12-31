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
        unscanned: 'Ikke skannet ennå. Koble karakterene til hver sin mappe og kjør Connector settings --send-drift etter at du har logget ut av spillet.',
        noMain: 'Gi en karakter rollen Hovedkarakter for å sammenligne de andre karakterene dine.',
        noPair: 'Skann minst én hovedkarakter og én annen karakter for å sammenligne dem.',
        noDrift: 'Ingen forskjeller blant oppføringene som er avlest for begge karakterene.',
        unavailable: 'Hvis en fil er utilgjengelig for én av karakterene, kan den ikke sammenlignes.',
        comparison: 'Sammenlign en annen karakter med hovedkarakteren',
        entry: 'Binding eller innstilling', alt: 'Annen karakter: verdi og filens alder', main: 'Hovedkarakter: verdi og filens alder',
        bindings: 'Binding', settings: 'Innstilling',
    },
});
