// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import { fillTemplate } from '../../Localization/fillTemplate.ts';
import { LootClause } from './LootClause.ts';
import { LootReset } from './LootReset.ts';
import { LootRole } from './LootRole.ts';
import type { LootRulesTerms } from './LootRulesTerms.ts';
import { LootTemplate } from './LootTemplate.ts';
import { UnreservedLoot } from './UnreservedLoot.ts';

export const lootRulesCardText = defineTranslations('en', {
    council: 'Loot council: {criteria}',
    raidImpact: 'raid impact', bestInSlot: 'BiS rank / horizon', upgradeSize: 'upgrade size', attendance: 'attendance', recentWins: 'recent wins',
    plusOne: 'MS+1: Main-spec before off-spec; +1 per win. {reset}',
    weekly: 'Reset weekly on Monday at 00:00 UTC.', perRaid: 'Reset each raid.',
    softReserve: 'Soft reserve: {reserves} per person. Roll to break ties. Unreserved drops: {unreserved}',
    openRoll: 'open roll.', mainSpecFirst: 'main-spec before off-spec.',
    priorityList: 'Priority list (first eligible wins):', item: 'Item {item}: {order}', seat: 'Seat {seat}',
    tank: 'Tank', healer: 'Healer', damage: 'Damage',
}, {
    nb: {
        council: 'Bytteråd: {criteria}',
        raidImpact: 'betydning for raidet', bestInSlot: 'BiS-rang / tidshorisont', upgradeSize: 'oppgraderingens størrelse', attendance: 'oppmøte', recentWins: 'nylige gevinster',
        plusOne: 'MS+1: Hovedspesialisering før sidespesialisering; +1 per gevinst. {reset}',
        weekly: 'Nullstilles hver mandag kl. 00:00 UTC.', perRaid: 'Nullstilles for hvert raid.',
        softReserve: 'Myk reservering: {reserves} per person. Likhet avgjøres med terningkast. Bytte uten reservering: {unreserved}',
        openRoll: 'åpent terningkast.', mainSpecFirst: 'hovedspesialisering før sidespesialisering.',
        priorityList: 'Prioritetsliste (den første som kan bruke gjenstanden, vinner):', item: 'Gjenstand {item}: {order}', seat: 'Plass {seat}',
        tank: 'Tank', healer: 'Healer', damage: 'Skade',
    },
});

/**
 * The rules as text to send to the group. It takes only the typed terms, so member labels, agreement details and
 * private notes cannot end up in a chat.
 */
export const formatLootRules = (terms: LootRulesTerms, locale: string): string => {
    const text = lootRulesCardText.forLocale(locale);
    switch (terms.template) {
        case LootTemplate.council: {
            const labels: Partial<Record<LootClause, string>> = {
                [LootClause.raidImpact]: text.raidImpact, [LootClause.bestInSlot]: text.bestInSlot,
                [LootClause.upgradeSize]: text.upgradeSize, [LootClause.attendance]: text.attendance,
                [LootClause.recentWins]: text.recentWins,
            };
            return fillTemplate(text.council, { criteria: terms.criteria.map(clause => labels[clause] ?? '').join(' → ') });
        }
        case LootTemplate.mainSpecPlusOne:
            return fillTemplate(text.plusOne, { reset: terms.reset === LootReset.weekly ? text.weekly : text.perRaid });
        case LootTemplate.softReserve:
            return fillTemplate(text.softReserve, { reserves: terms.reserves,
                unreserved: terms.unreserved === UnreservedLoot.openRoll ? text.openRoll : text.mainSpecFirst });
        case LootTemplate.priorityList: {
            const roles: Partial<Record<LootRole, string>> = {
                [LootRole.tank]: text.tank, [LootRole.healer]: text.healer, [LootRole.damage]: text.damage,
            };
            return [text.priorityList, ...terms.priorities.map(row => fillTemplate(text.item, { item: row.itemId,
                order: row.order.map(choice => roles[choice.role] ?? fillTemplate(text.seat, { seat: choice.seat })).join(' → ') }))].join('\n');
        }
        default:
            return '';
    }
};
