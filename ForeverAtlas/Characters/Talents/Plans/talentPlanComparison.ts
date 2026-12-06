// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterTalents } from '../Observing/TalentsQuery';
import type { PlannedTalent } from './planTypes';

export const talentKey = (row: PlannedTalent) => `${row.treeIndex}:${row.index}`;

export const observedRanks = (snapshot?: CharacterTalents): PlannedTalent[] => (snapshot?.tabs ?? []).flatMap(tab =>
    tab.talents.map(rank => ({ treeIndex: tab.index, treeName: tab.name ?? undefined,
        index: rank.index, name: rank.name, tier: rank.tier, column: rank.column, rank: rank.rank, maxRank: rank.maxRank })));

export const sameTalent = (left: PlannedTalent, right: PlannedTalent) => talentKey(left) === talentKey(right) &&
    left.name === right.name && left.tier === right.tier && left.column === right.column && left.maxRank === right.maxRank &&
    (left.treeName ?? undefined) === (right.treeName ?? undefined);

export const pointTotal = (ranks: PlannedTalent[]) => ranks.reduce((total, rank) => total + rank.rank, 0);

export const compareTalentRanks = (snapshot: CharacterTalents, target: PlannedTalent[]) => {
    const planned = new Map(target.map(row => [talentKey(row), row]));
    const observed = observedRanks(snapshot);
    const comparable = observed.flatMap(row => {
        const wanted = planned.get(talentKey(row));
        if (wanted && !sameTalent(wanted, row)) return [];
        if (wanted) planned.delete(talentKey(row));
        return [{ row, targetRank: wanted?.rank ?? 0 }];
    });
    return {
        changes: comparable.filter(({ row, targetRank }) => row.rank !== targetRank),
        missing: comparable.reduce((sum, { row, targetRank }) => sum + Math.max(0, targetRank - row.rank), 0),
        extra: comparable.reduce((sum, { row, targetRank }) => sum + Math.max(0, row.rank - targetRank), 0),
        uncertain: planned.size > 0 || snapshot.tabs.length === 0 || snapshot.tabs.some(tab =>
            tab.pointsSpent == null || tab.pointsSpent !== tab.talents.reduce((sum, row) => sum + row.rank, 0)),
    };
};
