// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const bestUseText = defineTranslations('en', {
    title: 'Best use of what you hold',
    ariaLabel: 'Best use of this item',
    headline: 'Best use: {use}',
    perUnit: '{price} each',
    heldTotal: 'for the {held} you hold: {total}',
    notHeld: 'None of this item is held by your characters, so there is no total.',
    noneValued: 'No use has an observed value yet. Each is listed below with what is missing.',
    alternatives: 'Uses that beat this',
    noClearAlternative: 'No other use beats this by {threshold}.',
    allUses: 'All uses and the basis of each value',
    unavailable: 'Not available',
    perUnitValue: '{price} each · {basis}',
    itemNumber: 'item #{id}',
    observedPrice: 'observed price',
    kind: { sell: 'Sell at auction', vendor: 'Sell to a vendor', craft: 'Craft', goal: 'Keep for a goal' },
}, {
    nb: {
        title: 'Beste bruk av det du har',
        ariaLabel: 'Beste bruk av denne gjenstanden',
        headline: 'Beste bruk: {use}',
        perUnit: '{price} per stk.',
        heldTotal: 'for de {held} du har: {total}',
        notHeld: 'Ingen av karakterene dine har denne gjenstanden, så det finnes ingen sum.',
        noneValued: 'Ingen bruk har en observert verdi ennå. Hver er listet under med det som mangler.',
        alternatives: 'Bruk som slår dette',
        noClearAlternative: 'Ingen annen bruk slår dette med {threshold}.',
        allUses: 'Alle bruksmåter og grunnlaget for hver verdi',
        unavailable: 'Ikke tilgjengelig',
        perUnitValue: '{price} per stk. · {basis}',
        itemNumber: 'gjenstand #{id}',
        observedPrice: 'observert pris',
        kind: { sell: 'Selg på auksjonen', vendor: 'Selg til en forhandler', craft: 'Lag', goal: 'Behold til et mål' },
    },
});
