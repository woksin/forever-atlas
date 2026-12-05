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
const deadlineOccurrence = ({ key, deadlineRevision }: GoalProgress) => deadlineRevision ? `${key}:deadline-revision:${deadlineRevision}` : key;

export const goalDeadlineNotificationsFor = (goals: readonly GoalProgress[], now: number,
    leadDays: number | undefined, text: GoalAlertText, locale?: string): NotificationCandidate[] => goals.flatMap((goal): NotificationCandidate[] => {
    const characterId = goal.ownerIds.length === 1 ? goal.ownerIds[0] : undefined;
    if (goal.state !== GoalState.open || !goal.deadline) return [];
    const deadline = goal.deadline.getTime();
    if (!Number.isFinite(deadline)) return [];
    if (deadline > now && (leadDays === undefined || deadline - now > leadDays * dayMs)) return [];
    const body = fillTemplate(text.deadlineBody, { name: goal.name, deadline: formatInstant(goal.deadline, undefined, locale) });
    const occurrence = deadlineOccurrence(goal);
    if (deadline <= now) return [{ key: goalAlertKey(occurrence, 'deadline-passed'), title: text.passed, body, characterId }];
    return [{ key: goalAlertKey(occurrence, 'deadline-soon'), title: text.approaching, body, characterId, validUntil: deadline - 1 }];
});
