// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const farmTimeCostText = defineTranslations('en', {
    range: 'about {fastHours} to {calmHours} h farming {route}',
    estimate: 'about {hours} h farming {route}',
    noRate: 'No farm rate yet',
    unavailable: 'Farm rate could not be loaded',
}, {
    nb: {
        range: 'omtrent {fastHours} til {calmHours} t med farming på {route}',
        estimate: 'omtrent {hours} t med farming på {route}',
        noRate: 'Ingen farmetakt ennå',
        unavailable: 'Farmetakten kunne ikke lastes inn',
    },
});
