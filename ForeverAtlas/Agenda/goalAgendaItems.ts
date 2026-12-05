// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { GoalProgress } from '../Goals/goalProgress';
import { GoalState } from '../Goals/Tree/Overview/GoalState';
import type { goalTreeText } from '../Goals/Tree/goalTreeText';
import type { AgendaItem } from './agendaItems';
import type { AgendaText } from './agendaText';

type StateText = ReturnType<typeof goalTreeText.forLocale>['state'];

const labels: Record<GoalState, keyof StateText> = {
    [GoalState.unknown]: 'unknown',
    [GoalState.open]: 'open',
    [GoalState.reached]: 'reached',
    [GoalState.markedDone]: 'markedDone',
};

const deadlineState = (state: GoalState, deadline: Date, now: Date): AgendaItem['state'] => {
    if (state === GoalState.reached || state === GoalState.markedDone) return 'ready';
    return deadline <= now ? 'due' : 'upcoming';
};

export const toAccountGoalAgendaItems = (goals: readonly GoalProgress[], now: Date, text: AgendaText, states: StateText): AgendaItem[] =>
    goals.flatMap((goal): AgendaItem[] => {
        if (!goal.deadline || !Number.isFinite(goal.deadline.getTime())) return [];
        const stateLabel = goal.state === GoalState.reached && !goal.reachedByObservation
            ? text.week.goalReached : states[labels[goal.state]];
        return [{
            key: goal.key,
            type: 'accountGoal',
            title: goal.name,
            detail: text.items.accountGoal,
            at: goal.deadline,
            ownerIds: goal.ownerIds,
            characterId: goal.ownerIds.length === 1 ? goal.ownerIds[0] : undefined,
            state: deadlineState(goal.state, goal.deadline, now),
            stateLabel,
        }];
    });
