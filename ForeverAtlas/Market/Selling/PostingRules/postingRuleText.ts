// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

const en = {
    title: 'Auction posting rules',
    holdFilter: 'Rule holds',
    baseline: 'Proceeds, listing values and CSV show baseline selling estimates. Follow the rule outcome for posting guidance.',
    help: 'Manual advice only. Item rules override subclass, class and default rules. Prices are per unit; duration and stack size are player assumptions. The cap is the maximum number of stacks to suggest per item and character.',
    scope: 'Rule scope', item: 'Item ID', category: 'Class ID', subclass: 'Subclass ID (optional)',
    scopes: { default: 'Default', item: 'Item', category: 'Category' },
    floor: 'Floor source', floors: { fixed: 'Fixed', vendor: 'Vendor sell', craft: 'Craft cost' },
    fixed: 'Fixed floor (copper)', multiplier: 'Floor multiplier (%)', undercutKind: 'Undercut type',
    undercuts: { percent: 'Percent', copper: 'Copper' }, undercut: 'Undercut amount', normal: 'Normal price (copper)', maximum: 'Maximum price (copper)',
    duration: 'Duration (hours)', stack: 'Stack size', cap: 'Posting cap (stacks)', keep: 'Keep quantity',
    save: 'Save rule', edit: 'Edit', remove: 'Remove', add: 'New rule', saved: 'Posting rules updated.', failure: 'The posting rule could not be changed.',
    categoryName: 'Class {classId}', subclassName: 'Class {classId}, subclass {subclassId}', itemName: 'Item {itemId}',
    post: 'Rule {scope}: suggest {price} each', hold: 'Rule {scope}: hold',
    plan: '{stack} per stack · {hours}h · cap {cap} stacks · keep {keep}', quantity: 'Suggested from this stock row: {quantity}',
    evidence: 'Candidate {candidate} · net floor {floor} per unit ({source}) · estimated net {net} per stack',
    feeEvidence: 'Fee evidence: {source} · {cut}% cut · {deposit} deposit at risk',
    assumptions: 'Workspace fee assumptions', band: 'Candidate vs. observed ask: {band}',
    bands: { below: 'Below', near: 'Near', above: 'Above' },
    reasons: {
        'rule-ask': 'Fresh labelled ask, undercut and capped by the rule.', 'rule-normal': 'A fresh observation explicitly shows no supply; using the normal price.',
        'below-floor': 'The candidate does not clear the net floor after fees.', 'market-unknown': 'No comparable fresh market observation.',
        'floor-unknown': 'The selected floor source is unavailable.', 'floor-limit': 'The net floor exceeds supported copper precision.', 'fees-unknown': 'Deposit at risk is unknown.',
        'price-limit': 'The proposed stack value exceeds supported copper precision.', 'protected-stock': 'This stock is bound or protected.',
        'stock-unknown': 'Available holdings are not confirmed.', 'quantity-limit': 'The reserve, stack size or posting cap leaves no quantity for this row.',
    },
};

export const postingRuleText = defineTranslations('en', en, {
    nb: {
        title: 'Auksjonsregler',
        holdFilter: 'Vent ifølge regel',
        baseline: 'Inntekt, oppføringsverdier og CSV viser grunnanslag for salg. Følg regelutfallet ved oppføring.',
        help: 'Kun manuelle råd. Gjenstandsregler overstyrer underklasse, klasse og standard. Priser er per enhet. Varighet og stabelstørrelse er dine antakelser. Taket begrenser antallet foreslåtte stabler per gjenstand og karakter.',
        scope: 'Regelområde', item: 'Gjenstands-ID', category: 'Klasse-ID', subclass: 'Underklasse-ID (valgfri)',
        scopes: { default: 'Standard', item: 'Gjenstand', category: 'Kategori' },
        floor: 'Kilde til prisgulv', floors: { fixed: 'Fast', vendor: 'Salgspris hos kjøpmann', craft: 'Produksjonskostnad' },
        fixed: 'Fast prisgulv (kobber)', multiplier: 'Multiplikator for prisgulv (%)', undercutKind: 'Type underbud',
        undercuts: { percent: 'Prosent', copper: 'Kobber' }, undercut: 'Underbud', normal: 'Normalpris (kobber)', maximum: 'Makspris (kobber)',
        duration: 'Varighet (timer)', stack: 'Stabelstørrelse', cap: 'Salgstak (stabler)', keep: 'Antall å beholde',
        save: 'Lagre regel', edit: 'Endre', remove: 'Fjern', add: 'Ny regel', saved: 'Auksjonsreglene er oppdatert.', failure: 'Auksjonsregelen kunne ikke endres.',
        categoryName: 'Klasse {classId}', subclassName: 'Klasse {classId}, underklasse {subclassId}', itemName: 'Gjenstand {itemId}',
        post: 'Regel {scope}: foreslår {price} per enhet', hold: 'Regel {scope}: vent',
        plan: '{stack} per stabel · {hours} t · tak {cap} stabler · behold {keep}', quantity: 'Foreslått fra denne beholdningsraden: {quantity}',
        evidence: 'Kandidat {candidate} · nettogulv {floor} per enhet ({source}) · estimert netto {net} per stabel',
        feeEvidence: 'Gebyrgrunnlag: {source} · {cut} % gebyr · {deposit} i risikoutsatt depositum',
        assumptions: 'Arbeidsområdets gebyrforutsetninger', band: 'Kandidat mot observert pris: {band}',
        bands: { below: 'Under', near: 'Nær', above: 'Over' },
        reasons: {
            'rule-ask': 'Fersk observert pris, underbudt og begrenset av regelen.', 'rule-normal': 'En fersk observasjon viser eksplisitt ingen tilbud. Normalprisen brukes.',
            'below-floor': 'Kandidaten når ikke nettogulvet etter gebyrer.', 'market-unknown': 'Ingen fersk, sammenlignbar markedsobservasjon.',
            'floor-unknown': 'Den valgte kilden til prisgulvet er ukjent.', 'floor-limit': 'Nettogulvet overstiger støttet kobberpresisjon.', 'fees-unknown': 'Risikoen for tap av depositum er ukjent.',
            'price-limit': 'Stabelverdien overstiger støttet kobberpresisjon.', 'protected-stock': 'Beholdningen er bundet eller beskyttet.',
            'stock-unknown': 'Tilgjengelig beholdning er ikke bekreftet.', 'quantity-limit': 'Reserve, stabelstørrelse eller salgstak gir ingen tilgjengelig mengde på denne raden.',
        },
    },
});

export interface RuleScope { itemId?: number; classId?: number; subclassId?: number }
export const scopeName = (scope: RuleScope, text: typeof en, fill: (template: string, values: Record<string, number>) => string) =>
    scope.itemId != null ? fill(text.itemName, { itemId: scope.itemId }) : scope.classId == null ? text.scopes.default :
        scope.subclassId == null ? fill(text.categoryName, { classId: scope.classId }) :
            fill(text.subclassName, { classId: scope.classId, subclassId: scope.subclassId });
