// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useMemo } from 'react';
import { Guid } from '@cratis/fundamentals';
import { AgendaNotificationSource } from '../Agenda/Notifications/AgendaNotificationSource';
import { GoalReachedRecorder } from '../Goals/Milestones/Observing/GoalReachedRecorder';
import { UndercutNotificationSource } from '../Market/Auctions/Monitoring/UndercutNotificationSource';
import { OpportunityNotificationSource } from '../Market/Opportunities/Alerts/OpportunityNotificationSource';
import { MarketAlertNotificationSource } from '../Market/Watchlist/AlertInbox/MarketAlertNotificationSource';
import { WeeklyReviewNotificationSource } from '../Recap/WeeklyReview/Notifications/WeeklyReviewNotificationSource';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { BrowserNotificationContext } from './BrowserNotificationContext';
import { notificationWorkspaceId } from './dispatchNotifications';
import { NotificationCategory } from './NotificationCategory';
import { useBrowserNotifications } from './useBrowserNotifications';

const Sources = ({ workspaceId, categories }: { workspaceId: Guid; categories: Record<NotificationCategory, boolean> }) => (
    <>
        {categories[NotificationCategory.Agenda] && <AgendaNotificationSource workspaceId={workspaceId} />}
        {categories[NotificationCategory.MarketAlerts] && <MarketAlertNotificationSource workspaceId={workspaceId} />}
        {categories[NotificationCategory.Opportunities] && <OpportunityNotificationSource workspaceId={workspaceId} />}
        {categories[NotificationCategory.Undercuts] && <UndercutNotificationSource workspaceId={workspaceId} />}
        {categories[NotificationCategory.WeeklyReview] && <WeeklyReviewNotificationSource workspaceId={workspaceId} />}
    </>
);

export const BrowserNotifications = ({ children }: { children: ReactNode }) => {
    const { selected: workspace } = useSelectedWorkspace();
    const id = notificationWorkspaceId(workspace);
    const workspaceId = useMemo(() => id ? Guid.parse(id) : undefined, [id]);
    const notifications = useBrowserNotifications(workspaceId);
    return (
        <BrowserNotificationContext.Provider value={notifications}>
            {workspaceId && <GoalReachedRecorder key={`goals-reached:${workspaceId}`} workspaceId={workspaceId} />}
            {workspaceId && notifications?.collectCandidates && notifications.deliveryPolicy && (
                <Sources key={workspaceId.toString()} workspaceId={workspaceId} categories={notifications.categories} />
            )}
            {children}
        </BrowserNotificationContext.Provider>
    );
};
