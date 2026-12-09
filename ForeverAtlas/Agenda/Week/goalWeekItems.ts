// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatCopper } from '../../Design/format';
import type { GoalProgress } from '../../Goals/goalProgress';
import { GoalState } from '../../Goals/Tree/Overview/GoalState';
import type { goalTreeText } from '../../Goals/Tree/goalTreeText';
import { fillTemplate } from '../../Localization/fillTemplate';
import type { AgendaText } from '../agendaText';
import type { WeekItem } from './weekItems';

type StateText = ReturnType<typeof goalTreeText.forLocale>['state'];
const stateLabels: Record<GoalState, keyof StateText> = {
    [GoalState.unknown]: 'unknown',
    [GoalState.open]: 'open',
    [GoalState.reached]: 'reached',
    [GoalState.markedDone]: 'markedDone',
};

const formatShortfall = (goal: GoalProgress, text: AgendaText['week']['goalShortfall'], locale: string): string | undefined => {
    if (goal.shortfall == null || goal.shortfall <= 0 || goal.state === GoalState.unknown) return undefined;
    const amount = goal.inCopper ? formatCopper(goal.shortfall, locale) : goal.shortfall.toLocaleString(locale);
    return fillTemplate(text[goal.shortfallBound ?? 'exact'], { amount });
};

export const goalWeekItems = (goals: GoalProgress[], nameOf: (id?: string) => string, characterId: string | undefined,
    text: AgendaText, states: StateText, locale: string): WeekItem[] => goals.flatMap((goal): WeekItem[] => {
    if (!goal.deadline || !Number.isFinite(goal.deadline.getTime()) || (characterId && !goal.ownerIds.includes(characterId))) return [];
    const owner = characterId || (goal.ownerIds.length === 1 ? goal.ownerIds[0] : undefined);
    const state = goal.state === GoalState.reached && !goal.reachedByObservation
        ? text.week.goalReached
        : states[stateLabels[goal.state]];
    const detail = formatShortfall(goal, text.week.goalShortfall, locale);
    const done = goal.state === GoalState.reached || goal.state === GoalState.markedDone;
    return [{
        key: goal.key,
        uid: goal.key,
        sourceLabel: goal.source === 'tree' ? text.week.sources.accountGoal : text.week.sources.goldGoal,
        title: goal.name,
        at: goal.deadline,
        statusLabel: detail ? fillTemplate(text.week.status.detail, { state, detail }) : state,
        statusTone: done ? 'success' : 'default',
        ownerKey: owner ?? 'account',
        ownerTitle: nameOf(owner),
    }];
});
