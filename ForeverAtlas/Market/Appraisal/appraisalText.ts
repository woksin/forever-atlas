// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const appraisalText = defineTranslations('en', {
    title: 'Appraise a list',
    selectScope: 'Select a workspace and market to appraise a list.',
    help: 'Paste item names or links, one per line, optionally with a quantity (20x Runecloth). Values use the latest observed ask in this market. Nothing is stored.',
    paste: 'Items to appraise',
    total: 'Total: {price}',
    partial: 'Partial total: {count} of {rows} items have no observed ask and are not counted.',
    complete: 'Every item has an observed ask.',
    item: 'Item',
    quantity: 'Quantity',
    unit: 'Unit ask',
    value: 'Value',
    noAsk: 'No observed ask',
    source: 'Source: {provider}',
    unmatched: 'Not recognised ({count})',
    unmatchedHelp: 'These lines are not in the observed catalog, or match more than one item.',
    skipped: '{count} lines past the first {max} were not read.',
}, {
    nb: {
        title: 'Verdsett en liste',
        selectScope: 'Velg et arbeidsområde og et marked for å verdsette en liste.',
        help: 'Lim inn gjenstandsnavn eller -lenker, ett per linje, eventuelt med antall (20x Runecloth). Verdiene bruker siste observerte salgspris i dette markedet. Ingenting lagres.',
        paste: 'Gjenstander som skal verdsettes',
        total: 'Sum: {price}',
        partial: 'Delsum: {count} av {rows} gjenstander har ingen observert salgspris og er ikke regnet med.',
        complete: 'Alle gjenstander har en observert salgspris.',
        item: 'Gjenstand',
        quantity: 'Antall',
        unit: 'Pris per stk.',
        value: 'Verdi',
        noAsk: 'Ingen observert salgspris',
        source: 'Kilde: {provider}',
        unmatched: 'Ikke gjenkjent ({count})',
        unmatchedHelp: 'Disse linjene finnes ikke i den observerte katalogen, eller passer til flere gjenstander.',
        skipped: '{count} linjer etter de første {max} ble ikke lest.',
    },
});
