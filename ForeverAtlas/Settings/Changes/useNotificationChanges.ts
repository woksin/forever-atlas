// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { BrowserNotificationContext } from '../../Notifications/BrowserNotificationContext';
import { defaultCategoryEnabled, isOptedIn } from '../../Notifications/browserNotificationPreferences';
import { GoalDeadlineLeadForWorkspace, SetGoalDeadlineLead } from '../../Notifications/Delivery/GoalDeadline/GoalDeadline';
import { defaultLeadDays } from '../../Notifications/Delivery/GoalDeadline/useGoalDeadlineLead';
import { defaultDeliveryPolicy, type DeliveryPolicy } from '../../Notifications/Delivery/Preferences/DeliveryPolicy';
import { SetNotificationDeliveryPreferences } from '../../Notifications/Delivery/Preferences/Preferences';
import { NotificationCategory } from '../../Notifications/NotificationCategory';
import { notificationsText } from '../../Notifications/notificationsText';
import { type SettingChangeGroup, settingReadStatus, workspaceSetting } from './settingChanges';

const path = '/settings#browser-notifications';
const deliveryFields = Object.keys(defaultDeliveryPolicy) as (keyof DeliveryPolicy)[];

const useGoalDeadlineChanges = (workspaceId?: Guid): SettingChangeGroup => {
    const { goalDeadlines } = useTranslation(notificationsText);
    const [query] = GoalDeadlineLeadForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const [command] = SetGoalDeadlineLead.use();
    const status = workspaceId ? settingReadStatus(query) : undefined;
    const stored = status === 'ready' && workspaceSetting(query.data, workspaceId);
    return {
        id: 'goal-deadlines', scope: 'workspace', status,
        rows: workspaceId && stored && stored.leadDays !== defaultLeadDays ? [{
            id: 'goal-deadlines', name: goalDeadlines.title, path,
            reset: () => {
                command.workspaceId = workspaceId;
                command.leadDays = defaultLeadDays;
                return command.execute();
            },
        }] : [],
    };
};

export const useNotificationChanges = (workspaceId?: Guid): SettingChangeGroup[] => {
    const { settings, categories, delivery } = useTranslation(notificationsText);
    const notifications = useContext(BrowserNotificationContext);
    const [command] = SetNotificationDeliveryPreferences.use();
    const goalDeadlines = useGoalDeadlineChanges(workspaceId);
    const browser: SettingChangeGroup = { id: 'notification-browser', scope: 'browserWorkspace', rows: [] };
    const workspace: SettingChangeGroup = { id: 'notification-delivery', scope: 'workspace', rows: [] };
    if (!workspaceId || !notifications || notifications.workspaceId.toString() !== workspaceId.toString()) return [browser, workspace, goalDeadlines];

    if (isOptedIn(workspaceId)) browser.rows.push({ id: 'opt-in', name: settings.title, path, reset: notifications.disable });
    for (const category of Object.values(NotificationCategory)) {
        if (notifications.categories[category] !== defaultCategoryEnabled(category)) browser.rows.push({
            id: category, name: `${settings.title}: ${categories[category]}`, path,
            reset: () => notifications.setCategory(category, defaultCategoryEnabled(category)),
        });
    }
    workspace.status = settingReadStatus(notifications.deliveryQuery);
    const policy = notifications.deliveryPolicy;
    if (workspace.status === 'ready' && policy && deliveryFields.some(field => policy[field] !== defaultDeliveryPolicy[field])) workspace.rows.push({
        id: 'delivery', name: delivery.title, path,
        reset: () => {
            command.workspaceId = workspaceId;
            Object.assign(command, defaultDeliveryPolicy);
            return command.execute();
        },
    });
    return [browser, workspace, goalDeadlines];
};
