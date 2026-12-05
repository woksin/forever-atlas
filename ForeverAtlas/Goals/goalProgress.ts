// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { GoldGoalStatus } from './Gold/GoldGoalStatus';
import type { GoldGoalProgress } from './Gold/Progress/Progress';
import { GoalMeasure } from './Tree/GoalMeasure';
import { GoalState } from './Tree/Overview/GoalState';
import type { GoalView } from './Tree/goalTreeModel';

export interface GoalProgress {
    key: string;
    name: string;
    source: 'gold' | 'tree';
    state: GoalState;
    deadline?: Date;
    ownerIds: string[];
    shortfall: number | null | undefined;
    shortfallBound?: 'upper' | 'lower';
    inCopper: boolean;
    observed: number | null | undefined;
    required: number | null | undefined;
    unobserved: number;
    goldScope?: string;
    reachedByObservation: boolean;
    countedMail?: boolean | null;
}

export const workspaceGoalOverview = <T extends { workspaceId: Guid }>(result: QueryResultWithState<T[]>, workspaceId: Guid): T | undefined =>
    result.isReady && result.isAuthorized && result.isSuccess
        ? result.data.find(row => row.workspaceId.toString() === workspaceId.toString())
        : undefined;

export const treeGoalProgress = (goal: GoalView): GoalProgress => ({
    key: `account-goal:${goal.goalId}`,
    name: goal.name,
    source: 'tree',
    state: goal.state,
    deadline: goal.deadline ? new Date(goal.deadline) : undefined,
    ownerIds: goal.owners.map(owner => owner.toString()),
    shortfall: goal.shortfall,
    shortfallBound: goal.isLowerBound ? 'upper' : goal.unknownOwners > 0 ? 'lower' : undefined,
    inCopper: goal.target.measure === GoalMeasure.gold,
    observed: goal.observed,
    required: goal.required,
    unobserved: goal.unknownOwners,
    goldScope: goal.linkedGoldCharacterId?.toString(),
    reachedByObservation: goal.reachedByObservation,
    countedMail: goal.countedMail,
});

export const goldGoalProgress = (goal: GoldGoalProgress): GoalProgress => ({
    key: `gold-goal:${goal.goalId}`,
    name: goal.name,
    source: 'gold',
    // Pace can be unknown even when gold was observed and the goal is open.
    state: goal.status === GoldGoalStatus.unknown ? GoalState.unknown : goal.status === GoldGoalStatus.reached ? GoalState.reached : GoalState.open,
    deadline: goal.deadline ? new Date(goal.deadline) : undefined,
    ownerIds: goal.characterId ? [goal.characterId.toString()] : [],
    shortfall: goal.remainingCopper,
    shortfallBound: goal.unobservedCharacters > 0 ? 'upper' : undefined,
    inCopper: true,
    observed: goal.observedCopper,
    required: goal.targetCopper,
    unobserved: goal.unobservedCharacters,
    goldScope: goal.characterId?.toString(),
    reachedByObservation: goal.status === GoldGoalStatus.reached,
});
