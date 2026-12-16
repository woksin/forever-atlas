// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const buyOrMakeText = defineTranslations('en', {
    title: 'Buy or make',
    scope: 'Only items one of your characters can make are compared.',
    stockRule: 'Reagents you already hold cost zero up to the quantity needed for each estimate; stock is not reserved across rows.',
    basis: 'Estimates use whole crafts, whole vendor bundles, and unit asks, not confirmed purchase quantities. Substitutes are priced as alternatives.',
    empty: 'None of the items on this checklist match a known recipe.',
    count: 'Count for {item}',
    invalidCount: 'Enter a whole number from 1 to {max}.',
    updating: 'Updating estimate…',
    unavailable: 'This estimate is unavailable.',
    buy: 'Buy: {total}',
    make: 'Make with {crafter}: {total}',
    cannotPrice: 'Cannot price',
    cheaper: 'Cheaper',
    ask: 'Ask: {price} each · {source}',
    vendor: 'Vendor: {price} per {count}',
    reagents: 'Reagents',
    reagentNeed: '{name}: {needed} needed, {held} held',
    itemId: 'Item #{id}',
}, {
    nb: {
        title: 'Kjøp eller lag',
        scope: 'Bare objekter en av karakterene dine kan lage, blir sammenlignet.',
        stockRule: 'Reagenser du allerede har, koster null opp til antallet som trengs for hvert anslag; beholdningen reserveres ikke på tvers av radene.',
        basis: 'Anslagene bruker hele produksjonsrunder, hele forhandlerpakker og stykkpriser, ikke bekreftede kjøpsmengder. Erstatninger prises som alternativer.',
        empty: 'Ingen av objektene i denne sjekklisten har en kjent oppskrift.',
        count: 'Antall for {item}',
        invalidCount: 'Skriv inn et heltall fra 1 til {max}.',
        updating: 'Oppdaterer anslaget…',
        unavailable: 'Dette anslaget er ikke tilgjengelig.',
        buy: 'Kjøp: {total}',
        make: 'Lag med {crafter}: {total}',
        cannotPrice: 'Kan ikke beregne pris',
        cheaper: 'Billigere',
        ask: 'Prisforlangende: {price} per stk. · {source}',
        vendor: 'Forhandler: {price} per {count} stk.',
        reagents: 'Reagenser',
        reagentNeed: '{name}: trenger {needed}, har {held}',
        itemId: 'Objekt #{id}',
    },
});
