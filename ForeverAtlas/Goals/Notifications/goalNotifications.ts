// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatInstant } from '../../Farming/money';
import { fillTemplate } from '../../Localization/fillTemplate';
import type { NotificationCandidate } from '../../Notifications/NotificationCandidate';
import type { notificationsText } from '../../Notifications/notificationsText';
import type { GoalProgress } from '../goalProgress';
import { GoalState } from '../Tree/Overview/GoalState';
import { goalAlertKey } from './goalAlertKeys';

type GoalAlertText = ReturnType<typeof notificationsText.forLocale>['goalAlerts'];
const dayMs = 24 * 60 * 60 * 1000;

const observedReaching = (prior: GoalProgress | undefined, current: GoalProgress): boolean =>
    prior !== undefined && (prior.state === GoalState.open || prior.state === GoalState.unknown) &&
    current.reachedByObservation && prior.required === current.required && prior.goldScope === current.goldScope &&
    prior.countedMail === current.countedMail &&
    current.observed != null && (prior.observed == null || current.observed > prior.observed || current.unobserved < prior.unobserved);

export const goalNotificationsFor = (goals: readonly GoalProgress[], previous: ReadonlyMap<string, GoalProgress>, now: number,
    leadDays: number | undefined, text: GoalAlertText, locale?: string): NotificationCandidate[] => goals.flatMap((goal): NotificationCandidate[] => {
    const characterId = goal.ownerIds.length === 1 ? goal.ownerIds[0] : undefined;
    if (observedReaching(previous.get(goal.key), goal)) {
        return [{ key: goalAlertKey(goal.key, 'observed-reached'), title: text.reached, body: goal.name, characterId }];
    }
    if (goal.state !== GoalState.open || !goal.deadline) return [];
    const deadline = goal.deadline.getTime();
    if (!Number.isFinite(deadline)) return [];
    if (deadline > now && (leadDays === undefined || deadline - now > leadDays * dayMs)) return [];
    const body = fillTemplate(text.deadlineBody, { name: goal.name, deadline: formatInstant(goal.deadline, undefined, locale) });
    if (deadline <= now) return [{ key: goalAlertKey(goal.key, 'deadline-passed'), title: text.passed, body, characterId }];
    return [{ key: goalAlertKey(goal.key, 'deadline-soon'), title: text.approaching, body, characterId, validUntil: deadline - 1 }];
});
