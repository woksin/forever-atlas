// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const listingValueText = defineTranslations('en', {
    title: 'Sell-through adjusted value',
    sort: 'Sort by estimated listing value',
    resetSort: 'Restore original order',
    estimated: 'Estimated {amount} per listing attempt',
    insufficient: 'Not enough outcomes',
    evidence: '{source} · {count} outcomes',
    item: 'Item overall',
    below: 'Below-market band',
    near: 'Near-market band',
    above: 'Above-market band',
    feeAssumption: 'Fees assumed, not verified on Forever',
    depositUnknown: 'Deposit unknown and omitted',
    unitPrice: 'Listing target: {amount} per item',
    workshopNote: 'Listing value uses one craft’s output in the selected market, before crafting costs. It needs a fresh real price and uses the workspace auction fee assumptions.',
}, {
    nb: {
        title: 'Salgsjustert verdi',
        sort: 'Sorter etter anslått oppføringsverdi',
        resetSort: 'Gjenopprett opprinnelig rekkefølge',
        estimated: 'Anslått {amount} per oppføringsforsøk',
        insufficient: 'Ikke nok utfall',
        evidence: '{source} · {count} utfall',
        item: 'Varen samlet',
        below: 'Prisintervall under markedet',
        near: 'Prisintervall nær markedet',
        above: 'Prisintervall over markedet',
        feeAssumption: 'Gebyrer antatt, ikke bekreftet på Forever',
        depositUnknown: 'Ukjent depositum er ikke medregnet',
        unitPrice: 'Målpris: {amount} per vare',
        workshopNote: 'Oppføringsverdien gjelder resultatet av én produksjon i valgt marked, før produksjonskostnader. Anslaget krever en oppdatert reell pris og bruker arbeidsområdets forutsetninger for auksjonsgebyrer.',
    },
});
