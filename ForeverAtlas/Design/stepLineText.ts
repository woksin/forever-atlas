// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const stepLineText = defineTranslations('en', {
    window: 'Observations from the last 90 days.',
    summary: 'Latest: {latest} on {date}. Observed range: {low} to {high}.',
    gap: 'Not observed',
}, {
    nb: {
        window: 'Observasjoner fra de siste 90 dagene.',
        summary: 'Sist observert: {latest} den {date}. Observert spenn: {low} til {high}.',
        gap: 'Ikke observert',
    },
});
