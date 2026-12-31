// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const holdingsExportText = defineTranslations('en', {
    title: 'Export holdings as CSV',
    description: 'Choose one dataset and the columns to include. The CSV is built on this device and is not uploaded.',
    dataset: 'Dataset',
    columns: 'Columns to include',
    close: 'Close',
    download: 'Download CSV',
    loading: 'Reading workspace holdings…',
    failed: 'Could not export the holdings. Try again.',
    empty: 'No holdings were observed in this dataset. The file contains only the selected headers.',
    datasets: {
        roster: 'Character roster', items: 'Items by location', currencies: 'Currencies', professions: 'Professions', reputation: 'Reputation',
    },
    labels: {
        character: 'Character', characterId: 'Character ID', region: 'Region', ruleset: 'Ruleset', class: 'Class', race: 'Race', level: 'Level', faction: 'Faction',
        location: 'Location', itemId: 'Item ID', itemName: 'Item name', quantity: 'Quantity', currencyId: 'Currency ID', currencyName: 'Currency name',
        unit: 'Unit', maximum: 'Maximum', profession: 'Profession', skill: 'Skill', maxSkill: 'Maximum skill', factionId: 'Faction ID',
        factionName: 'Faction name', standing: 'Standing', value: 'Value', source: 'Source', observedAt: 'Observed at (UTC)', ageInDays: 'Age in days',
    },
}, {
    nb: {
        title: 'Eksporter beholdning som CSV',
        description: 'Velg ett datasett og kolonnene du vil ta med. CSV-filen lages på denne enheten og lastes ikke opp.',
        dataset: 'Datasett',
        columns: 'Kolonner du vil ta med',
        close: 'Lukk',
        download: 'Last ned CSV',
        loading: 'Leser beholdningen i arbeidsområdet …',
        failed: 'Kunne ikke eksportere beholdningen. Prøv igjen.',
        empty: 'Ingen beholdning er observert i dette datasettet. Filen inneholder bare de valgte kolonneoverskriftene.',
        datasets: {
            roster: 'Karakteroversikt', items: 'Gjenstander etter plassering', currencies: 'Valutaer', professions: 'Yrker', reputation: 'Omdømme',
        },
        labels: {
            character: 'Karakter', characterId: 'Karakter-ID', region: 'Region', ruleset: 'Regelsett', class: 'Klasse', race: 'Rase', level: 'Nivå', faction: 'Fraksjon',
            location: 'Plassering', itemId: 'Gjenstands-ID', itemName: 'Gjenstandsnavn', quantity: 'Antall', currencyId: 'Valuta-ID', currencyName: 'Valutanavn',
            unit: 'Enhet', maximum: 'Maksimum', profession: 'Yrke', skill: 'Ferdighet', maxSkill: 'Maksimal ferdighet', factionId: 'Fraksjons-ID',
            factionName: 'Fraksjonsnavn', standing: 'Omdømmenivå', value: 'Verdi', source: 'Kilde', observedAt: 'Observert (UTC)', ageInDays: 'Alder i dager',
        },
    },
});
