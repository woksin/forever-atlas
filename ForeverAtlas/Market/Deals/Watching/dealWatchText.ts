// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

const en = {
    title: 'Deal watch',
    help: 'Manual checklist from your imported scans. Prices and availability may have changed; verify everything in the auction house. Nothing is bought automatically.',
    expiry: 'Scans at least {hours} hours old, or without a verified scan time, are marked stale.',
    noRules: 'Set a buy rule to start watching your imported asks.',
    noSignals: 'No imported minimum ask matches your rules in this market.',
    more: '{count} more signals not shown.',
    itemName: 'Item {itemId}', categoryName: 'Class {classId}', subclassName: 'Class {classId}, subclass {subclassId}',
    prices: 'Minimum ask {ask} · ceiling {ceiling} per unit · {gap} below ceiling',
    reference: 'Price basis: {basis} ({price})',
    quantity: 'Stack quantity: {quantity} · minimum wanted: {minimum}',
    unknownQuantity: 'Stack quantity: unknown · verify minimum {minimum} in game',
    unknownAge: 'Listing age: unknown',
    scan: '{source} · scanned {time}', inferred: '{source} · scan no later than {time} (file time)',
    scanDay: '{source} · scan day {day} (estimate)',
    stale: 'Stale scan', fixture: 'Synthetic demo', checked: 'Mark {item} as checked in game',
    resale: 'One-unit resale scenario: {margin} after {cut}% cut and {deposit} at-risk deposit, at {price} ({basis}).',
    resaleWithoutDeposit: 'One-unit resale scenario: {margin} after {cut}% cut, before unknown deposit, at {price} ({basis}).',
    rules: 'Buy rules', precedence: 'Item overrides subclass, class and default. All ceilings are per unit; buyers pay no auction fee.',
    scope: 'Rule scope', scopes: { default: 'Default', item: 'Item', category: 'Category' },
    item: 'Item ID', category: 'Class ID', subclass: 'Subclass ID (optional)',
    priceBasis: 'Ceiling basis', fixedCopper: 'Ceiling (copper)', percent: '% of reference', minimum: 'Minimum quantity',
    bases: { fixed: 'Fixed copper', 'scan-median': 'Same scan median ask', 'earlier-typical': 'Earlier typical price (same source)' },
    sources: { 'auctionator-scan': 'Auctionator', 'ahdb-scan': 'AHDB', 'auctioneer-classic-era-scan': 'Auctioneer (Classic Era)', fixture: 'Offline fixture' },
    purpose: 'Purpose link (optional)', purposes: { none: 'None', goal: 'For a goal', restock: 'For restock', craft: 'For crafting' },
    ruleSummary: '{scope}: {ceiling} · minimum {minimum}', referenceCeiling: '{percent}% of {basis}',
    save: 'Save rule', edit: 'Edit', remove: 'Remove', add: 'New rule', saved: 'Buy rules updated.', failure: 'Could not change the buy rule.',
};

export const dealWatchText = defineTranslations('en', en, {
    nb: {
        title: 'Kuppvarsling',
        help: 'Manuell sjekkliste fra dine importerte skanninger. Pris og tilgjengelighet kan ha endret seg; sjekk alt i auksjonshuset. Ingenting kjøpes automatisk.',
        expiry: 'Skanninger som er minst {hours} timer gamle eller mangler bekreftet tidspunkt, merkes som utdaterte.',
        noRules: 'Lagre en kjøpsregel for å følge med på importerte tilbud.',
        noSignals: 'Ingen importerte minstepriser passer reglene dine i dette markedet.',
        more: '{count} flere treff vises ikke.',
        itemName: 'Gjenstand {itemId}', categoryName: 'Klasse {classId}', subclassName: 'Klasse {classId}, underklasse {subclassId}',
        prices: 'Minstepris {ask} · pristak {ceiling} per enhet · {gap} under taket',
        reference: 'Prisgrunnlag: {basis} ({price})',
        quantity: 'Antall i stabel: {quantity} · ønsket minimum: {minimum}',
        unknownQuantity: 'Antall i stabel: ukjent · sjekk minimum {minimum} i spillet',
        unknownAge: 'Auksjonens alder: ukjent',
        scan: '{source} · skannet {time}', inferred: '{source} · skannet senest {time} (filtid)',
        scanDay: '{source} · skannedag {day} (anslag)',
        stale: 'Utdatert skanning', fixture: 'Syntetisk demo', checked: 'Merk {item} som sjekket i spillet',
        resale: 'Scenario for videresalg av én enhet: {margin} etter {cut} % gebyr og {deposit} i risikoutsatt depositum, ved {price} ({basis}).',
        resaleWithoutDeposit: 'Scenario for videresalg av én enhet: {margin} etter {cut} % gebyr, før ukjent depositum, ved {price} ({basis}).',
        rules: 'Kjøpsregler', precedence: 'Gjenstand overstyrer underklasse, klasse og standard. Pristak er per enhet; kjøper betaler ikke auksjonsgebyr.',
        scope: 'Regelområde', scopes: { default: 'Standard', item: 'Gjenstand', category: 'Kategori' },
        item: 'Gjenstands-ID', category: 'Klasse-ID', subclass: 'Underklasse-ID (valgfri)',
        priceBasis: 'Grunnlag for pristak', fixedCopper: 'Pristak (kobber)', percent: '% av referansepris', minimum: 'Minste antall',
        bases: { fixed: 'Fast beløp i kobber', 'scan-median': 'Medianpris fra samme skanning', 'earlier-typical': 'Tidligere typisk pris (samme kilde)' },
        sources: { 'auctionator-scan': 'Auctionator', 'ahdb-scan': 'AHDB', 'auctioneer-classic-era-scan': 'Auctioneer (Classic Era)', fixture: 'Frakoblet demo' },
        purpose: 'Formålslenke (valgfri)', purposes: { none: 'Ingen', goal: 'Til et mål', restock: 'Til påfyll', craft: 'Til produksjon' },
        ruleSummary: '{scope}: {ceiling} · minimum {minimum}', referenceCeiling: '{percent} % av {basis}',
        save: 'Lagre regel', edit: 'Endre', remove: 'Fjern', add: 'Ny regel', saved: 'Kjøpsreglene er oppdatert.', failure: 'Kjøpsregelen kunne ikke endres.',
    },
});

export type Scope = { itemId?: number; classId?: number; subclassId?: number };
export const buyScopeLabel = (scope: Scope, text: typeof en, fill: (template: string, values: Record<string, number>) => string) =>
    scope.itemId != null ? fill(text.itemName, { itemId: scope.itemId }) : scope.classId == null ? text.scopes.default :
        scope.subclassId == null ? fill(text.categoryName, { classId: scope.classId }) :
            fill(text.subclassName, { classId: scope.classId, subclassId: scope.subclassId });
