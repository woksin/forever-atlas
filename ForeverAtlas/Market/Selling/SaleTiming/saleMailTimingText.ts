// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const saleMailTimingText = defineTranslations('en', {
    title: 'When my sale mail was sent',
    note: 'Your own auction history, not the market’s. Send times are estimated by subtracting 30 days from the mail expiry. In Classic, sale mail arrives about an hour after the sale; the delay on Forever is unverified. Ledger rows without matching sale mail are not counted.',
    buckets: 'Weekday and hour are separate views of the same sales, in {zone}. Each bucket needs at least {minimum} sales to show totals.',
    empty: 'No completed auction sale mail with a usable expiry has been observed.',
    weekday: 'Weekday',
    hour: 'Hour of day',
    count: 'Sales',
    netCopper: 'Net proceeds (copper)',
    tooFew: 'Too few sales',
}, {
    nb: {
        title: 'Når salgsposten min ble sendt',
        note: 'Din egen auksjonshistorikk, ikke markedets. Sendetiden anslås ved å trekke 30 dager fra postens utløpstid. I Classic kommer salgsposten omtrent en time etter salget. Forsinkelsen på Forever er ikke bekreftet. Regnskapsrader uten tilhørende salgspost telles ikke med.',
        buckets: 'Ukedag og klokkeslett viser de samme salgene på to måter, i tidssonen {zone}. Hver gruppe trenger minst {minimum} salg før tallene vises.',
        empty: 'Ingen salgspost for fullførte auksjonssalg med brukbar utløpstid er observert.',
        weekday: 'Ukedag',
        hour: 'Tid på døgnet',
        count: 'Salg',
        netCopper: 'Netto inntekt (kobber)',
        tooFew: 'For få salg',
    },
});
