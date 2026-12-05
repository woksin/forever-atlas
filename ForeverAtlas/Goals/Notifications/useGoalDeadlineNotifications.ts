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
import { goldGoalProgress, treeGoalProgress, workspaceGoalOverview } from '../goalProgress';
import { goalDeadlineNotificationsFor } from './goalDeadlineNotifications';

export const useGoalDeadlineNotifications = (workspaceId: Guid, now: Date, goldGoals: QueryResultWithState<GoldGoalOverview[]>) => {
    const announce = useContext(BrowserNotificationContext)?.announce;
    const { goalAlerts: text } = useTranslation(notificationsText);
    const locale = useLocale()?.formatLocale;
    const { leadDays } = useGoalDeadlineLead(workspaceId);
    const [trees] = GoalTreeInWorkspace.use({ workspaceId });
    const tree = workspaceGoalOverview(trees, workspaceId);
    const gold = workspaceGoalOverview(goldGoals, workspaceId);
    const treeProgress = useMemo(() => tree?.containsDemoData ? [] : tree?.goals.map(treeGoalProgress), [tree]);
    const goldProgress = useMemo(() => gold?.containsDemoData ? [] : gold?.goals.map(goldGoalProgress), [gold]);

    useEffect(() => {
        const current = [...(treeProgress ?? []), ...(goldProgress ?? [])];
        announce?.(NotificationCategory.Agenda, goalDeadlineNotificationsFor(current, Date.now(), leadDays, text, locale));
    }, [announce, now, leadDays, text, locale, treeProgress, goldProgress]);
};
