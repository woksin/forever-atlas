// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const collectionScoreText = defineTranslations('en', {
    title: 'Collection score',
    ariaLabel: 'Collection score',
    label: 'Your collection score',
    value: '{percent}%',
    none: '—',
    basis: 'Weighted mean of {count} observed categories, total weight {weight}. Computed from your own observations only.',
    noneBasis: 'No tracked category has an observed catalog total yet, so there is no score.',
    weights: 'Weights',
    track: 'Track {kind}',
    weight: 'Weight of {kind}',
    reset: 'Reset to equal weights',
    detail: '{kind}: {collected} of {total} · {percent}% · weight {weight} · contributes {contribution} points',
    notObserved: '{kind}: not observed (no known total, left out of the score, not counted as 0%)',
    notTracked: '{kind}: not tracked',
    past: 'Earlier values',
    noEarlier: 'No earlier observation. Collections keep no dated history yet, so the score is compared only with your own values once they exist.',
    kinds: { mounts: 'Mounts', companions: 'Pets', toys: 'Toys', titles: 'Titles', reputations: 'Reputations' },
}, {
    nb: {
        title: 'Samlingsscore',
        ariaLabel: 'Samlingsscore',
        label: 'Din samlingsscore',
        value: '{percent} %',
        none: '—',
        basis: 'Vektet snitt av {count} observerte kategorier, samlet vekt {weight}. Beregnet bare fra dine egne observasjoner.',
        noneBasis: 'Ingen valgt kategori har et observert katalogtotal ennå, så det finnes ingen score.',
        weights: 'Vekter',
        track: 'Følg {kind}',
        weight: 'Vekt for {kind}',
        reset: 'Tilbakestill til like vekter',
        detail: '{kind}: {collected} av {total} · {percent} % · vekt {weight} · bidrar med {contribution} poeng',
        notObserved: '{kind}: ikke observert (ukjent total, utelatt fra scoren, ikke regnet som 0 %)',
        notTracked: '{kind}: følges ikke',
        past: 'Tidligere verdier',
        noEarlier: 'Ingen tidligere observasjon. Samlinger har ingen datert historikk ennå, så scoren sammenlignes bare med dine egne verdier når de finnes.',
        kinds: { mounts: 'Riddyr', companions: 'Kjæledyr', toys: 'Leker', titles: 'Titler', reputations: 'Omdømme' },
    },
});
