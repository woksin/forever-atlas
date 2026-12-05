// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const collectionProgressText = defineTranslations('en', {
    title: 'Collection progress',
    notice: 'Character rows show what each character reported, not what the game shares across the account. AllTheThings account caches are separate below.',
    character: 'Character observations · {name}',
    context: 'Account alias: {account} · Ruleset: {ruleset}',
    unknown: 'Unknown',
    workspace: 'Across alts · workspace observations, not account-wide ownership',
    demo: 'Synthetic fixture',
    empty: 'No characters to show collection progress for.',
    observed: '{count} observed',
    noEvidence: 'Not observed in imported data',
    covered: '{seen} of {total} catalog entries observed',
    missing: 'Missing from observations · catalog only',
    missingNotice: 'Missing from observations is not proof that you do not own it.',
    next: 'Quick leads to check',
    reputation: '{name}: {points} reputation to Exalted from the last observation',
    vendor: '{name} · {price} · {vendor}, {zone} · seen {time}',
    vendorNotice: 'Priced recipe vendor sightings, cheapest first. Verify stock, access and whether you already know the recipe.',
    kinds: {
        mounts: 'Mounts', companions: 'Pets and companions', toys: 'Toys', titles: 'Titles',
        reputations: 'Exalted reputations', recipes: 'Known recipes', rareDrops: 'Rare-or-better personal loot',
    },
}, {
    nb: {
        title: 'Samlefremgang',
        notice: 'Karakterradene viser hva hver karakter rapporterte, ikke hva spillet deler på kontoen. AllTheThings viser sine kontodata separat nedenfor.',
        character: 'Karakterobservasjoner · {name}',
        context: 'Kontoalias: {account} · Regelsett: {ruleset}',
        unknown: 'Ukjent',
        workspace: 'På tvers av karakterer · observasjoner i arbeidsområdet, ikke felles eierskap på kontoen',
        demo: 'Syntetiske testdata',
        empty: 'Ingen karakterer å vise samlefremgang for.',
        observed: '{count} observert',
        noEvidence: 'Ikke observert i importerte data',
        covered: '{seen} av {total} katalogoppføringer observert',
        missing: 'Mangler i observasjonene · kun fra katalogen',
        missingNotice: 'At noe mangler i observasjonene, beviser ikke at du ikke eier det.',
        next: 'Enkle muligheter å sjekke',
        reputation: '{name}: {points} omdømmepoeng til Exalted ved siste observasjon',
        vendor: '{name} · {price} · {vendor}, {zone} · sett {time}',
        vendorNotice: 'Oppskrifter med observert kjøpspris hos selgere, billigste først. Sjekk lager, tilgang og om du allerede kan oppskriften.',
        kinds: {
            mounts: 'Riddyr', companions: 'Kjæledyr og følgesvenner', toys: 'Leker', titles: 'Titler',
            reputations: 'Omdømme på Exalted-nivå', recipes: 'Kjente oppskrifter', rareDrops: 'Eget bytte av sjelden eller høyere kvalitet',
        },
    },
});
