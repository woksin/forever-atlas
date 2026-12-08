// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const watchlistHistoryText = defineTranslations('en', {
    changes: {
        groupChanged: 'Watchlist group changed: {label}',
        itemOrganized: 'Watchlist groups or tags changed for {item}',
        wantedItemAdded: 'Wanted item {item} added for {owner}',
        wantedItemChanged: 'Wanted item {item} for {owner} changed',
        wantedItemRemoved: 'Wanted item {item} for {owner} removed',
    },
}, {
    nb: {
        changes: {
            groupChanged: 'Overvåkingsgruppe endret: {label}',
            itemOrganized: 'Overvåkingsgrupper eller etiketter endret for {item}',
            wantedItemAdded: 'Ønsket {item} ble lagt til for {owner}',
            wantedItemChanged: 'Ønsket {item} for {owner} ble endret',
            wantedItemRemoved: 'Ønsket {item} for {owner} ble fjernet',
        },
    },
});
