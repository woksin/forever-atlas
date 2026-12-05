// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { GoldGoalStatus } from './Gold/GoldGoalStatus';
import type { GoldGoalProgress } from './Gold/Progress/Progress';
import { GoalKind } from './Milestones/GoalKind';
import { GoalMeasure } from './Tree/GoalMeasure';
import { GoalState } from './Tree/Overview/GoalState';
import type { GoalView } from './Tree/goalTreeModel';

export interface GoalProgress {
    key: string;
    name: string;
    source: 'gold' | 'tree';
    state: GoalState;
    deadline?: Date;
    deadlineRevision?: number;
    ownerIds: string[];
    shortfall: number | null | undefined;
    shortfallBound?: 'upper' | 'lower';
    inCopper: boolean;
    reachedByObservation: boolean;
}

export const workspaceGoalOverview = <T extends { workspaceId: Guid }>(result: QueryResultWithState<T[]>, workspaceId: Guid): T | undefined =>
    result.isReady && result.isAuthorized && result.isSuccess
        ? result.data.find(row => row.workspaceId.toString() === workspaceId.toString())
        : undefined;

export const goalKey = (kind: GoalKind, id: Guid): string => `${kind === GoalKind.gold ? 'gold-goal' : 'account-goal'}:${id}`;

export const treeGoalProgress = (goal: GoalView): GoalProgress => ({
    key: goalKey(GoalKind.account, goal.goalId),
    name: goal.name,
    source: 'tree',
    state: goal.state,
    deadline: goal.deadline ? new Date(goal.deadline) : undefined,
    deadlineRevision: goal.deadlineRevision,
    ownerIds: goal.owners.map(owner => owner.toString()),
    shortfall: goal.shortfall,
    shortfallBound: goal.isLowerBound ? 'upper' : goal.unknownOwners > 0 ? 'lower' : undefined,
    inCopper: goal.target.measure === GoalMeasure.gold,
    reachedByObservation: goal.reachedByObservation,
});

/** Preserve workspace-wide scope, but never treat a retired-only assignment as workspace-wide. */
export const forActiveGoalOwners = (goals: readonly GoalProgress[], activeIds: ReadonlySet<string>): GoalProgress[] =>
    goals.flatMap(goal => {
        if (goal.ownerIds.length === 0) return [goal];
        const ownerIds = goal.ownerIds.filter(id => activeIds.has(id));
        return ownerIds.length > 0 ? [{ ...goal, ownerIds }] : [];
    });

export const goldGoalProgress = (goal: GoldGoalProgress): GoalProgress => ({
    key: goalKey(GoalKind.gold, goal.goalId),
    name: goal.name,
    source: 'gold',
    // Pace can be unknown even when gold was observed and the goal is open.
    state: goal.status === GoldGoalStatus.unknown ? GoalState.unknown : goal.status === GoldGoalStatus.reached ? GoalState.reached : GoalState.open,
    deadline: goal.deadline ? new Date(goal.deadline) : undefined,
    ownerIds: goal.characterId ? [goal.characterId.toString()] : [],
    shortfall: goal.remainingCopper,
    shortfallBound: goal.unobservedCharacters > 0 ? 'upper' : undefined,
    inCopper: true,
    reachedByObservation: goal.status === GoldGoalStatus.reached,
});
