// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const sourceYieldText = defineTranslations('en', {
    title: 'Yield by loot source',
    note: 'Estimates use the whole session’s active time. Each row is a contribution to total yield, not a rate at that source or realized profit. Item prices use observed asks (minimum to median when available) or a vendor floor; confirmed loot coin is included.',
    partial: 'Some receipts or sources could not be captured.',
    unverified: 'Capture is not yet verified on Forever.',
    none: 'No confirmed receipts or attributable loot coin were captured.',
    source: 'Source',
    received: 'Received items',
    unpriced: 'Unpriced items',
    coin: 'Looted coin',
    estimate: 'Estimated gold/hour contribution',
    askAge: 'Oldest ask: {when}',
    floorAge: 'Oldest vendor floor: {when}',
    evidence: 'Price evidence',
    receipt: 'Confirmed receipts',
    creature: 'Creature', chest: 'Chest', herb: 'Herb gathering', ore: 'Mining', skinning: 'Skinning', disenchant: 'Disenchanting',
    fishing: 'Fishing', object: 'Object', unknown: 'Unknown',
}, {
    nb: {
        title: 'Utbytte per lootkilde',
        note: 'Estimatene bruker hele øktens aktive tid. Hver rad er et bidrag til samlet utbytte, ikke en rate ved kilden eller realisert fortjeneste. Gjenstander verdsettes med observerte prisantydninger (minimum til median når tilgjengelig) eller en selgerpris. Bekreftede mynter fra loot er inkludert.',
        partial: 'Noen mottak eller kilder kunne ikke registreres.',
        unverified: 'Registreringen er ennå ikke verifisert i Forever.',
        none: 'Ingen bekreftede mottak eller lootmynter med kjent tilknytning ble registrert.',
        source: 'Kilde',
        received: 'Mottatte gjenstander',
        unpriced: 'Gjenstander uten pris',
        coin: 'Mynter fra loot',
        estimate: 'Anslått bidrag i gull per time',
        askAge: 'Eldste prisantydning: {when}',
        floorAge: 'Eldste selgerpris: {when}',
        evidence: 'Prisgrunnlag',
        receipt: 'Bekreftede mottak',
        creature: 'Skapning', chest: 'Kiste', herb: 'Urtesanking', ore: 'Gruvedrift', skinning: 'Flåing', disenchant: 'Disenchanting',
        fishing: 'Fiske', object: 'Objekt', unknown: 'Ukjent',
    },
});

export const sourceLabels = (text: ReturnType<typeof sourceYieldText.forLocale>): ReadonlyMap<string, string> => new Map([
    ['creature', text.creature], ['chest', text.chest], ['herb', text.herb], ['ore', text.ore],
    ['skinning', text.skinning], ['disenchant', text.disenchant], ['fishing', text.fishing], ['object', text.object], ['unknown', text.unknown],
]);
