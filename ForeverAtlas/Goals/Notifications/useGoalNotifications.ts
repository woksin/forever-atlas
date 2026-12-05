// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useEffect, useMemo, useRef } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { QueryResultWithState } from '@cratis/arc/queries';
import type { Guid } from '@cratis/fundamentals';
import { BrowserNotificationContext } from '../../Notifications/BrowserNotificationContext';
import { useGoalDeadlineLead } from '../../Notifications/Delivery/GoalDeadline/useGoalDeadlineLead';
import { NotificationCategory } from '../../Notifications/NotificationCategory';
import { notificationsText } from '../../Notifications/notificationsText';
import type { GoldGoalOverview } from '../Gold/Progress/Progress';
import { GoalTreeInWorkspace } from '../Tree/Overview/Overview';
import { goldGoalProgress, GoalProgress, treeGoalProgress, workspaceGoalOverview } from '../goalProgress';
import { goalNotificationsFor } from './goalNotifications';

export const useGoalNotifications = (workspaceId: Guid, now: Date, goldGoals: QueryResultWithState<GoldGoalOverview[]>) => {
    const announce = useContext(BrowserNotificationContext)?.announce;
    const { goalAlerts: text } = useTranslation(notificationsText);
    const locale = useLocale()?.formatLocale;
    const { leadDays } = useGoalDeadlineLead(workspaceId);
    const [trees] = GoalTreeInWorkspace.use({ workspaceId });
    const tree = workspaceGoalOverview(trees, workspaceId);
    const gold = workspaceGoalOverview(goldGoals, workspaceId);
    const treeProgress = useMemo(() => tree?.containsDemoData ? [] : tree?.goals.map(treeGoalProgress), [tree]);
    const goldProgress = useMemo(() => gold?.containsDemoData ? [] : gold?.goals.map(goldGoalProgress), [gold]);
    const previous = useRef(new Map<string, GoalProgress>());

    useEffect(() => {
        // Each source can load independently. Its first snapshot seeds reached detection, but already-open
        // deadlines are eligible immediately; opening a tab does not re-announce a goal already reached.
        const current = [...(treeProgress ?? []), ...(goldProgress ?? [])];
        const candidates = goalNotificationsFor(current, previous.current, Date.now(), leadDays, text, locale);
        const next = new Map(current.map(goal => [goal.key, goal] as const));
        for (const [key, goal] of previous.current) {
            if (goal.source === 'tree' ? !treeProgress : !goldProgress) next.set(key, goal);
        }
        previous.current = next;
        announce?.(NotificationCategory.Agenda, candidates);
    }, [announce, now, leadDays, text, locale, treeProgress, goldProgress]);
};
