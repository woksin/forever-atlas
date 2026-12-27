// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const saleTimingText = defineTranslations('en', {
    title: 'When to post: sale timing',
    note: 'Mail arrival is not the sale moment. These are times when your auction mail was observed, not when your auction sold or expired.',
    grid: 'Sale and expiry mail by local weekday and hour',
    legend: 'Each cell shows sale mails above expiry mails. Stronger shading for each count indicates more mail.',
    noMail: 'No sale or expiry mail observed in the last {days} days. The grid appears with the first one.',
    window: 'Last {days} days · {zone}',
    notEnoughSales: 'Not enough sales to identify a pattern (at least 10 sale mails needed).',
    cluster: 'Sales cluster {days} {hours} (mail observed).',
    noCluster: 'No clear cluster in observed sale mail.',
    day: 'Weekday',
    hour: 'Hour starting at',
    sales: 'Sale mails',
    expiries: 'Expiry mails',
}, {
    nb: {
        title: 'Når bør jeg legge ut? Salgstidspunkt',
        note: 'Når posten kommer, er ikke det samme som salgstidspunktet. Tidene viser når auksjonsposten din ble observert, ikke når varen ble solgt eller auksjonen utløp.',
        grid: 'Salgs- og utløpspost etter lokal ukedag og time',
        legend: 'Hver rute viser salgspost over utløpspost. Sterkere farge for hvert tall betyr mer post.',
        noMail: 'Ingen salgs- eller utløpspost observert de siste {days} dagene. Rutenettet vises når den første kommer.',
        window: 'Siste {days} dager · {zone}',
        notEnoughSales: 'For få salg til å se et mønster (krever minst 10 salgsposter).',
        cluster: 'Flest salg {days} kl. {hours} (observert post).',
        noCluster: 'Ingen tydelig samling av observert salgspost.',
        day: 'Ukedag',
        hour: 'Timen som begynner kl.',
        sales: 'Salgspost',
        expiries: 'Utløpspost',
    },
});
