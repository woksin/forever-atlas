// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useEffect, useMemo } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { QueryResultWithState } from '@cratis/arc/queries';
import type { Guid } from '@cratis/fundamentals';
import { BrowserNotificationContext } from '../../Notifications/BrowserNotificationContext';
import { useGoalDeadlineLead } from '../../Notifications/Delivery/GoalDeadline/useGoalDeadlineLead';
import { NotificationCategory } from '../../Notifications/NotificationCategory';
import { notificationsText } from '../../Notifications/notificationsText';
import type { GoldGoalOverview } from '../Gold/Progress/Progress';
import { GoalTreeInWorkspace } from '../Tree/Overview/Overview';
import { type GoalProgress, forActiveGoalOwners, goldGoalProgress, treeGoalProgress, workspaceGoalOverview } from '../goalProgress';
import { goalDeadlineNotificationsFor } from './goalDeadlineNotifications';

const playerGoalProgress = <T>(overview: { containsDemoData: boolean; goals: T[] } | undefined, toProgress: (goal: T) => GoalProgress) =>
    overview?.containsDemoData ? [] : overview?.goals.map(toProgress);

export const useGoalDeadlineNotifications = (workspaceId: Guid, now: Date, goldGoals: QueryResultWithState<GoldGoalOverview[]>,
    activeIds: ReadonlySet<string>) => {
    const announce = useContext(BrowserNotificationContext)?.announce;
    const { goalAlerts: text } = useTranslation(notificationsText);
    const locale = useLocale()?.formatLocale;
    const { leadDays } = useGoalDeadlineLead(workspaceId);
    const [trees] = GoalTreeInWorkspace.use({ workspaceId });
    const tree = workspaceGoalOverview(trees, workspaceId);
    const gold = workspaceGoalOverview(goldGoals, workspaceId);
    const treeProgress = useMemo(() => playerGoalProgress(tree, treeGoalProgress), [tree]);
    const goldProgress = useMemo(() => playerGoalProgress(gold, goldGoalProgress), [gold]);

    useEffect(() => {
        const checkedAt = Date.now();
        if (treeProgress) {
            const deadlines = goalDeadlineNotificationsFor(forActiveGoalOwners(treeProgress, activeIds), checkedAt, leadDays, text, locale);
            announce?.(NotificationCategory.Agenda, deadlines, 'goal-tree-deadlines');
        }
        if (goldProgress) {
            const deadlines = goalDeadlineNotificationsFor(forActiveGoalOwners(goldProgress, activeIds), checkedAt, leadDays, text, locale);
            announce?.(NotificationCategory.Agenda, deadlines, 'gold-goal-deadlines');
        }
    }, [announce, now, leadDays, text, locale, treeProgress, goldProgress, activeIds]);
};
