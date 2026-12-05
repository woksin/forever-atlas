// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const stockText = defineTranslations('en', {
    free: 'Workspace free stock (bags and bank): {quantity}',
    unknown: 'Unknown',
    estimate: '{range} (estimate from last observations)',
    openRange: '{low} free from fresh observations; upper end unknown',
    overClaimed: 'Over-claimed by {quantity}',
    observedShortfall: 'Over-claimed by {quantity} against observed stock; actual stock may differ.',
    freshShortfall: 'Fresh observations alone fall short of claims by {quantity}.',
    checkBeforeSelling: 'Check these claims before selling any of this item.',
    stackWarning: 'Selling this stack may use claimed stock. Check the claims first.',
    neverSell: 'On the Never sell list. This rule has no quantity and is not deducted from free stock.',
    showDetails: 'Stock claims for {item}',
    hideDetails: 'Hide stock claims for {item}',
    unavailable: 'Stock details unavailable.',
    claims: 'Claims',
    totals: 'Last observed in bags and bank: {held} · Counted claims: {claimed}',
    noClaims: 'No claims recorded.',
    quantity: '{quantity} requested, {counted} counted',
    noQuantity: 'No quantity; not counted',
    holdings: 'Holdings across active characters',
    noHoldings: 'No active characters with inventory to check.',
    excluded: 'Not included in free stock',
    sources: {
        keepList: 'Never sell', reserve: 'Workspace reserve', restock: 'Restock target', craft: 'Production plan', wanted: 'Wanted item', goal: 'Goal', opportunityPlan: 'Opportunity plan', questNeed: 'Quest need',
    },
    locations: { bags: 'Bags', bank: 'Bank', mail: 'Mail', equipped: 'Equipped', auction: 'Listed at auction' },
}, {
    nb: {
        free: 'Ledig beholdning i arbeidsområdet (sekker og bank): {quantity}',
        unknown: 'Ukjent',
        estimate: '{range} (anslag fra siste observasjoner)',
        openRange: '{low} ledig ut fra ferske observasjoner; øvre grense er ukjent',
        overClaimed: 'Kravene overstiger beholdningen med {quantity}',
        observedShortfall: 'Kravene overstiger observert beholdning med {quantity}; faktisk beholdning kan avvike.',
        freshShortfall: 'Ferske observasjoner alene dekker ikke kravene. Det mangler {quantity}.',
        checkBeforeSelling: 'Sjekk disse kravene før du selger noe av denne gjenstanden.',
        stackWarning: 'Salg av denne stabelen kan bruke beholdning det er gjort krav på. Sjekk kravene først.',
        neverSell: 'På listen «Selg aldri». Regelen har ikke noe antall og trekkes ikke fra ledig beholdning.',
        showDetails: 'Vis krav til beholdning for {item}',
        hideDetails: 'Skjul krav til beholdning for {item}',
        unavailable: 'Beholdningsdetaljene er ikke tilgjengelige.',
        claims: 'Krav',
        totals: 'Sist observert i sekker og bank: {held} · Medregnede krav: {claimed}',
        noClaims: 'Ingen registrerte krav.',
        quantity: '{quantity} ønsket, {counted} medregnet',
        noQuantity: 'Uten antall; ikke medregnet',
        holdings: 'Beholdning på tvers av aktive figurer',
        noHoldings: 'Ingen aktive figurer med beholdning å sjekke.',
        excluded: 'Ikke medregnet i ledig beholdning',
        sources: {
            keepList: 'Selg aldri', reserve: 'Reserve i arbeidsområdet', restock: 'Påfyllingsmål', craft: 'Produksjonsplan', wanted: 'Ønsket gjenstand', goal: 'Mål', opportunityPlan: 'Mulighetsplan', questNeed: 'Oppdragsbehov',
        },
        locations: { bags: 'Sekker', bank: 'Bank', mail: 'Post', equipped: 'Utstyrt', auction: 'Lagt ut på auksjon' },
    },
});
EOF