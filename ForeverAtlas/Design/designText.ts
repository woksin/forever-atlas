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
    emptyState: {
        noImport: 'Nothing has been imported into this workspace yet.',
        noImportAction: 'Import data',
        filtered: 'No data matches the current filter.',
        filteredAction: 'Clear filter',
        needsSetting: 'This is switched off in your settings.',
        needsSettingAction: 'Open settings',
        needsAddon: 'This needs data from the addon, which has not reported it yet.',
        needsAddonAction: 'Open data coverage',
        demo: 'The demo workspace does not include this data.',
        demoAction: 'Import your own data',
        dataQualityAction: 'Open data quality inbox',
        onboardingAction: 'Choose an onboarding preset',
    },
    evidence: {
        complete: 'Complete',
        partial: 'Partial',
        unknown: 'Unknown',
        known: 'Known',
        stale: 'Stale',
        olderThanDefault: 'Older than default',
        customLimit: 'Custom age limit',
        estimate: 'Estimate',
        demo: 'Demo data',
        observed: 'Observed {time}',
        neverObserved: 'Never observed',
        rangeTo: 'to',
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
    rowWindow: {
        showing: 'Showing the first {shown} of {total} rows. Search and filters cover all of them.',
        more: 'Show more rows',
    },
}, {
    nb: {
        query: {
            unauthorized: 'Du har ikke tilgang til å se dette.',
            failure: 'Dette kunne ikke lastes inn. Prøv igjen om litt.',
            loading: 'Laster inn',
            empty: 'Ingenting her ennå.',
        },
        emptyState: {
            noImport: 'Ingenting er importert til dette arbeidsområdet ennå.',
            noImportAction: 'Importer data',
            filtered: 'Ingen data passer med gjeldende filter.',
            filteredAction: 'Fjern filter',
            needsSetting: 'Dette er slått av i innstillingene dine.',
            needsSettingAction: 'Åpne innstillinger',
            needsAddon: 'Dette trenger data fra tillegget, som ikke har rapportert det ennå.',
            needsAddonAction: 'Åpne datadekning',
            demo: 'Demoarbeidsområdet inneholder ikke disse dataene.',
            demoAction: 'Importer dine egne data',
            dataQualityAction: 'Åpne innboksen for datakvalitet',
            onboardingAction: 'Velg en oppstartsprofil',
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
            rangeTo: 'til',
            olderThanDefault: 'Eldre enn standardgrensen',
            customLimit: 'Egendefinert aldersgrense',
        },
        priceBasis: {
            'vendor': 'Forhandler (syntetisk katalog)',
            'auction': 'Auksjon',
            'owned-vendor-floor': 'I beholdningen, verdsatt til salgspris hos forhandler',
            'craft': 'Laget av materialer',
            'disenchant': 'Disenchant',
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
        rowWindow: {
            showing: 'Viser de første {shown} av {total} radene. Søk og filtre gjelder alle.',
            more: 'Vis flere rader',
        },
    },
});
