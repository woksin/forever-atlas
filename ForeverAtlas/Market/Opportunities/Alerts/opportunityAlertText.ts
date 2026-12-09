// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const opportunityAlertText = defineTranslations('en', {
    title: 'Watched market opportunity',
    below: '{item}: observed ask {price} at or below your threshold in {market}. Observed {when}. Verify in game.',
    above: '{item}: observed ask {price} at or above your threshold in {market}. Observed {when}. Verify in game.',
    item: 'Item #{id}',
}, {
    nb: {
        title: 'Overvåket markedsmulighet',
        below: '{item}: observert pris {price} på eller under grensen din i {market}. Observert {when}. Sjekk i spillet.',
        above: '{item}: observert pris {price} på eller over grensen din i {market}. Observert {when}. Sjekk i spillet.',
        item: 'Gjenstand #{id}',
    },
});
