// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const mailboxGoldText = defineTranslations('en', {
    title: 'Gold waiting in mail',
    amount: 'Gold waiting in mail: {amount}',
    partialAmount: 'Gold seen in part of the inbox: {amount}',
    claimable: 'Claimable, not yet in your gold',
    observed: 'Observed {age}',
    expiry: 'Soonest observed expiry: {time}',
    unknownExpiry: 'Expiry unknown',
    unverified: 'Client reading unverified',
    unknown: 'No attached-gold reading. Open the mailbox in game and import again.',
}, {
    nb: {
        title: 'Gull som venter i posten',
        amount: 'Gull som venter i posten: {amount}',
        partialAmount: 'Gull observert i deler av innboksen: {amount}',
        claimable: 'Kan hentes, men er ikke med i gullbeholdningen ennå',
        observed: 'Observert {age}',
        expiry: 'Tidligste observerte utløp: {time}',
        unknownExpiry: 'Ukjent utløp',
        unverified: 'Ubekreftet klientavlesning',
        unknown: 'Ingen avlesning av gull i posten. Åpne postkassen i spillet og importer på nytt.',
    },
});
