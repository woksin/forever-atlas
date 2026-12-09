// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const sellSettingsHistoryText = defineTranslations('en', {
    changes: {
        keepAdded: 'Keep rule added for {item}',
        keepRemoved: 'Keep rule removed for {item}',
        postingRuleChanged: 'Auction posting rule changed',
        assumptionsChanged: 'Auction fee assumptions changed',
    },
}, {
    nb: {
        changes: {
            keepAdded: 'Behold-regel lagt til for {item}',
            keepRemoved: 'Behold-regel fjernet for {item}',
            postingRuleChanged: 'Auksjonsregelen ble endret',
            assumptionsChanged: 'Forutsetningene for auksjonsgebyrer ble endret',
        },
    },
});
