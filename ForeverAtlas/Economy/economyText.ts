// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const economyText = defineTranslations('en', {
    vendorFloor: {
        synthetic: 'Synthetic catalog ({source})',
        observed: 'Observed item catalog',
    },
}, {
    nb: {
        vendorFloor: {
            synthetic: 'Syntetisk katalog ({source})',
            observed: 'Observert gjenstandskatalog',
        },
    },
});
