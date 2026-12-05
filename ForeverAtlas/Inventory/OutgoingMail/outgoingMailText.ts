// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const outgoingMailText = defineTranslations('en', {
    title: 'Outgoing mail',
    notice: 'Sent items with no newer complete inbox observation for the recipient. Delivery is unconfirmed; these rows are separate from holdings and totals.',
    item: 'Item',
    itemFallback: 'Item #{id}',
    quantity: 'Quantity',
    sender: 'Sender',
    status: 'Status',
    sentAt: 'Sent at',
    inMailTo: 'In mail to {recipient}',
}, {
    nb: {
        title: 'Utgående post',
        notice: 'Sendte gjenstander uten en nyere, fullstendig observasjon av mottakerens innboks. Levering er ikke bekreftet. Disse radene vises separat fra beholdning og summer.',
        item: 'Gjenstand',
        itemFallback: 'Gjenstand #{id}',
        quantity: 'Antall',
        sender: 'Avsender',
        status: 'Status',
        sentAt: 'Sendt',
        inMailTo: 'I post til {recipient}',
    },
});
