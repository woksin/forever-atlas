// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../Localization/fillTemplate';
import { NotificationCategory } from '../NotificationCategory';
import { notificationsText } from '../notificationsText';

export type DeliveryText = ReturnType<typeof notificationsText.forLocale>['delivery'];

export const showDesktopNotification = (title: string, body: string, tag: string, open?: () => void): boolean => {
    try {
        const notification = new Notification(title, { body, tag });
        if (open) notification.onclick = () => {
            window.focus();
            open();
            notification.close();
        };
        return true;
    } catch {
        // The browser or OS can reject delivery even with permission.
        return false;
    }
};

export const showCategoryGroup = (category: NotificationCategory, count: number, tag: string,
    { workspaceId, text, navigate }: { workspaceId: string; text: DeliveryText; navigate: (path: string) => void }) => {
    const params = new URLSearchParams({ workspace: workspaceId });
    const page = category === NotificationCategory.Agenda ? '/agenda' : '/alerts';
    if (page === '/alerts') params.set('kind', category);
    return showDesktopNotification(fillTemplate(text.groupTitles[category], { count }), text.groupBody, tag, () => navigate(`${page}?${params}`));
};

export const showQuietSummary = (workspaceId: string, count: number, text: DeliveryText, navigate: (path: string) => void) => {
    const params = new URLSearchParams({ workspace: workspaceId });
    showDesktopNotification(text.summaryTitle, fillTemplate(count === 1 ? text.summaryOne : text.summaryMany, { count }),
        `quiet-summary:${workspaceId}`, () => navigate(`/alerts?${params}`));
};
