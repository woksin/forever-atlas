// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const tablePreferencesText = defineTranslations('en', {
    title: 'Table preferences',
    columns: 'Optional columns',
    sort: 'Default sort',
    defaultOrder: 'Original table order',
    direction: 'Sort direction',
    ascending: 'Ascending',
    descending: 'Descending',
    rowLimit: 'Row limit',
    reset: 'Reset table preferences',
    savedView: 'Using a saved view’s table preferences. Edits and reset change only this browser’s defaults.',
    failed: 'Could not change table preferences in this browser.',
}, {
    nb: {
        title: 'Tabellinnstillinger',
        columns: 'Valgfrie kolonner',
        sort: 'Standardsortering',
        defaultOrder: 'Opprinnelig rekkefølge',
        direction: 'Sorteringsretning',
        ascending: 'Stigende',
        descending: 'Synkende',
        rowLimit: 'Radgrense',
        reset: 'Tilbakestill tabellinnstillinger',
        savedView: 'Bruker tabellinnstillingene fra en lagret visning. Endringer og tilbakestilling gjelder bare standardinnstillingene i denne nettleseren.',
        failed: 'Kunne ikke endre tabellinnstillingene i denne nettleseren.',
    },
});
