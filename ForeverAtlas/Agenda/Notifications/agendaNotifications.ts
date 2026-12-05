// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { NotificationCandidate } from '../../Notifications/NotificationCandidate';
import { AgendaItem, formatUntil } from '../agendaItems';
import { TimerStatus } from '../Timers/TimerStatus';

export type AgendaNotification = NotificationCandidate;

const mailWindowMs = 24 * 3600000;

/**
 * What deserves a browser notification now: a reminder that came due, mail expiring within 24 hours according to a
 * snapshot that is not stale, a gold goal deadline within 24 hours, a repair need from a snapshot that is not stale, and a cooldown that became ready since the previous check. Items that were already
 * ready when the tab opened are not announced, only transitions seen while it is open.
 */
export const notificationsFor = (items: AgendaItem[], now: Date, previousCheck: Date, nameOf: (id?: string) => string): AgendaNotification[] =>
    items.flatMap((item): AgendaNotification[] => {
        const owner = item.characterId ? `${nameOf(item.characterId)} · ` : '';
        if (item.type === 'repair') {
            // No time of its own: announced once per equipment snapshot (the detail carries its observation time), never from a stale one.
            return item.state === 'stale' ? [] : [{ key: `${item.key}@${item.detail}`, title: 'Repair needed', body: `${owner}${item.detail}` }];
        }
        if (!item.at) return [];
        if (item.type === 'goldGoal') {
            const until = item.at.getTime() - now.getTime();
            return until > 0 && until <= mailWindowMs
                ? [{ key: `${item.key}@${item.at.getTime()}`, title: 'Gold goal deadline soon', body: `${owner}${item.title} · ${formatUntil(item.at, now)}` }]
                : [];
        }
        if (item.reminder) {
            return item.at <= now ? [{ key: `${item.key}@${item.at.getTime()}`, title: 'Reminder due', body: `${owner}${item.title}` }] : [];
        }
        if (item.mail) {
            const until = item.at.getTime() - now.getTime();
            return !item.mail.isStale && until > 0 && until <= mailWindowMs
                ? [{ key: `${item.key}@${item.at.getTime()}`, title: 'Mail expires soon', body: `${owner}${formatUntil(item.at, now)} (as of the last import; returned-to-sender behaviour is unverified)` }]
                : [];
        }
        const becameReady = item.timer && !item.timer.heldBySharedGroup && item.timer.status !== TimerStatus.stale
            && item.at <= now && item.at > previousCheck;
        return becameReady ? [{ key: `${item.key}@${item.at.getTime()}`, title: 'Cooldown ready', body: `${owner}${item.title}` }] : [];
    });
