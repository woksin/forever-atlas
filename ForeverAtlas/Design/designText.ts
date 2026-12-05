// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const designText = defineTranslations('en', {
    query: {
        unauthorized: 'You are not authorized to view this.',
        failure: 'This could not be loaded. Try again shortly.',
        loading: 'Loading',
        empty: 'Nothing here yet.',
    },
    evidence: {
        complete: 'Complete',
        partial: 'Partial',
        unknown: 'Unknown',
        known: 'Known',
        stale: 'Stale',
        estimate: 'Estimate',
        demo: 'Demo data',
        observed: 'Observed {time}',
        neverObserved: 'Never observed',
    },
    priceBasis: {
        'vendor': 'Vendor (fixture catalog)',
        'auction': 'Auction',
        'owned-vendor-floor': 'Owned, valued at vendor sale price',
        'craft': 'Crafted from reagents',
        'disenchant': 'Disenchant',
    },
    fixture: {
        catalog: 'Catalog',
        notice: 'Item names, vendor prices and recipes come from a synthetic fixture catalog, not verified game data.',
    },
    time: {
        never: 'Never',
        justNow: 'just now',
        compactPast: '{value}{unit} ago',
    },
}, {
    nb: {
        query: {
            unauthorized: 'Du har ikke tilgang til å se dette.',
            failure: 'Dette kunne ikke lastes inn. Prøv igjen om litt.',
            loading: 'Laster inn',
            empty: 'Ingenting her ennå.',
        },
        evidence: {
            complete: 'Fullstendig',
            partial: 'Delvis',
            unknown: 'Ukjent',
            known: 'Kjent',
            stale: 'Utdatert',
            estimate: 'Anslag',
            demo: 'Demodata',
            observed: 'Observert {time}',
            neverObserved: 'Aldri observert',
        },
        priceBasis: {
            'vendor': 'Forhandler (syntetisk katalog)',
            'auction': 'Auksjon',
            'owned-vendor-floor': 'I beholdningen, verdsatt til salgspris hos forhandler',
            'craft': 'Laget av materialer',
            'disenchant': 'Avfortrylling',
        },
        fixture: {
            catalog: 'Katalog',
            notice: 'Navn på gjenstander, forhandlerpriser og oppskrifter er fra en syntetisk katalog, ikke bekreftede spilldata.',
        },
        time: {
            never: 'Aldri',
            justNow: 'akkurat nå',
            compactPast: 'for {value}{unit} siden',
        },
    },
});
