import { LootClause } from './LootClause.ts';
import type { lootRulesText } from './lootRulesText.ts';

export type LootRulesText = ReturnType<typeof lootRulesText.forLocale>;

/** Every loot rule an award can carry, with its label. The first five are the council criteria. */
export const lootClauses = (text: LootRulesText) => [
    { value: LootClause.raidImpact, label: text.raidImpact }, { value: LootClause.bestInSlot, label: text.bis },
    { value: LootClause.upgradeSize, label: text.upgrade }, { value: LootClause.attendance, label: text.attendance },
    { value: LootClause.recentWins, label: text.recentWins }, { value: LootClause.mainSpec, label: text.ms },
    { value: LootClause.offSpec, label: text.os }, { value: LootClause.reserve, label: text.reserve },
    { value: LootClause.tieRoll, label: text.tieRoll }, { value: LootClause.openRoll, label: text.openRoll },
    { value: LootClause.priority, label: text.priority },
];
