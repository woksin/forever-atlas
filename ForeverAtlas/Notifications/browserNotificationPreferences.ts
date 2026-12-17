// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { NotificationCategory } from './NotificationCategory';

// Keep the workspace opt-in already stored by Agenda.
const enabledKey = (workspaceId: Guid) => `forever-atlas.agenda.notifications.${workspaceId}`;
const categoryPrefix = (workspaceId: Guid) => `forever-atlas.notifications.${workspaceId}.`;
const categoryKey = (workspaceId: Guid, category: NotificationCategory) => `${categoryPrefix(workspaceId)}${category}`;

const readPreference = (key: string) => {
    try {
        return localStorage.getItem(key);
    } catch {
        return null;
    }
};

const writePreference = (key: string, value?: string) => {
    try {
        if (value === undefined) localStorage.removeItem(key);
        else localStorage.setItem(key, value);
    } catch {
        // Opt-in is not available if the browser blocks storage.
    }
};

export const browserPermission = (): NotificationPermission | 'unsupported' =>
    typeof window !== 'undefined' && 'Notification' in window ? Notification.permission : 'unsupported';

export const isOptedIn = (workspaceId: Guid) => readPreference(enabledKey(workspaceId)) === 'on';
export const setOptIn = (workspaceId: Guid, enabled: boolean) => writePreference(enabledKey(workspaceId), enabled ? 'on' : undefined);
export const setCategoryEnabled = (workspaceId: Guid, category: NotificationCategory, enabled: boolean) =>
    writePreference(categoryKey(workspaceId, category), enabled ? 'on' : 'off');

export const defaultCategoryEnabled = (category: NotificationCategory) => category === NotificationCategory.Agenda;

export const isCategoryEnabled = (workspaceId: Guid, category: NotificationCategory) => {
    const stored = readPreference(categoryKey(workspaceId, category));
    return stored === null ? defaultCategoryEnabled(category) : stored === 'on';
};

export const isNotificationPreferenceChange = (workspaceId: Guid, key: string | null) =>
    key === null || key === enabledKey(workspaceId) || key.startsWith(categoryPrefix(workspaceId));

export const readBrowserPreferences = (workspaceId: Guid) => {
    const permission = browserPermission();
    return {
        permission,
        enabled: permission === 'granted' && isOptedIn(workspaceId),
        categories: {
            [NotificationCategory.Agenda]: isCategoryEnabled(workspaceId, NotificationCategory.Agenda),
            [NotificationCategory.MarketAlerts]: isCategoryEnabled(workspaceId, NotificationCategory.MarketAlerts),
            [NotificationCategory.Opportunities]: isCategoryEnabled(workspaceId, NotificationCategory.Opportunities),
            [NotificationCategory.Undercuts]: isCategoryEnabled(workspaceId, NotificationCategory.Undercuts),
            [NotificationCategory.WeeklyReview]: isCategoryEnabled(workspaceId, NotificationCategory.WeeklyReview),
        },
    };
};
