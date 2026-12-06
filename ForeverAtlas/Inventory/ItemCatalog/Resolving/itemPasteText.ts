// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const itemPasteText = defineTranslations('en', {
    label: 'Item',
    hint: 'Paste an item link, itemstring, item ID or exact catalog name.',
    pending: 'Checking the observed catalog…',
    failed: 'Could not check the observed catalog.',
    invalid: 'Enter one item link, itemstring, positive item ID or exact name.',
    unknownId: '{kind} → #{id} is not in the observed catalog.',
    unknownName: 'No exact name match in the observed catalog.',
    ambiguous: 'More than one item has this name. Use an item ID or link.',
    understood: '{kind} → {name} (#{id})',
    item: '{name} (#{id})',
    idOnly: '#{id}',
    kind: { link: 'Item link', itemstring: 'Itemstring', id: 'Item ID', name: 'Exact name' },
}, {
    nb: {
        label: 'Gjenstand',
        hint: 'Lim inn en gjenstandslenke, gjenstandsstreng, gjenstands-ID eller et eksakt katalognavn.',
        pending: 'Sjekker den observerte katalogen…',
        failed: 'Kunne ikke sjekke den observerte katalogen.',
        invalid: 'Skriv inn én gjenstandslenke, gjenstandsstreng, positiv gjenstands-ID eller ett eksakt navn.',
        unknownId: '{kind} → #{id} finnes ikke i den observerte katalogen.',
        unknownName: 'Ingen eksakte navnetreff i den observerte katalogen.',
        ambiguous: 'Flere gjenstander har dette navnet. Bruk en gjenstands-ID eller -lenke.',
        understood: '{kind} → {name} (#{id})',
        item: '{name} (#{id})',
        idOnly: '#{id}',
        kind: { link: 'Gjenstandslenke', itemstring: 'Gjenstandsstreng', id: 'Gjenstands-ID', name: 'Eksakt navn' },
    },
});
