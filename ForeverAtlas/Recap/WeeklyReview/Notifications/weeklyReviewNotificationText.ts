// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const weeklyReviewNotificationText = defineTranslations('en', {
    title: 'Your week',
    gold: '{amount} recorded net gold',
    levels: 'Levels gained: {count}',
    activities: 'Recorded activities: {count}',
}, {
    nb: {
        title: 'Uken din',
        gold: '{amount} registrert nettogull',
        levels: 'Nivåer opp: {count}',
        activities: 'Registrerte aktiviteter: {count}',
    },
});
