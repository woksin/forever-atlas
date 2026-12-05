// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { NotificationCandidate } from './NotificationCandidate';
import { NotificationCategory } from './NotificationCategory';
import { browserPermission, isCategoryEnabled, isOptedIn } from './browserNotificationPreferences';
import { claimNotification, readLegacyAgendaHistory } from './notificationHistory';

const isCurrent = (candidate: NotificationCandidate) => Date.now() <= (candidate.validUntil ?? Infinity);

const canAnnounce = (workspaceId: Guid, category: NotificationCategory) => browserPermission() === 'granted' &&
    isOptedIn(workspaceId) && isCategoryEnabled(workspaceId, category);

const deliver = async (candidate: NotificationCandidate, key: string, canDeliver: () => boolean) => {
    if (!(await claimNotification(key))) return;
    if (!canDeliver() || !isCurrent(candidate)) return;
    new Notification(candidate.title, { body: candidate.body, tag: key });
    return new Date();
};

const wasAnnouncedByAgenda = (history: Set<string>, category: NotificationCategory, candidate: NotificationCandidate) =>
    category === NotificationCategory.Agenda && history.has(candidate.key);

export const createDispatcher = (workspaceId: Guid, isActiveWorkspace: () => boolean,
    record: (workspaceId: Guid, category: NotificationCategory, candidate: NotificationCandidate, firedAt: Date) => void) => {
    const legacyAgendaHistory = readLegacyAgendaHistory(workspaceId.toString());
    const attempted = new Set<string>();

    return (category: NotificationCategory, candidates: NotificationCandidate[]) => {
        if (!canAnnounce(workspaceId, category)) return;
        const canDeliver = () => isActiveWorkspace() && canAnnounce(workspaceId, category);
        for (const candidate of candidates) {
            if (wasAnnouncedByAgenda(legacyAgendaHistory, category, candidate) || !isCurrent(candidate)) continue;
            const key = JSON.stringify([workspaceId.toString(), category, candidate.key]);
            if (attempted.has(key)) continue;
            attempted.add(key);
            void deliver(candidate, key, canDeliver).then(firedAt => {
                if (firedAt) record(workspaceId, category, candidate, firedAt);
            }).catch(() => { /* The browser may reject delivery even with permission. */ });
        }
    };
};
