// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { NotificationCandidate } from '../../Notifications/NotificationCandidate';
import { AgendaItem, formatUntil } from '../agendaItems';
import { TimerStatus } from '../Timers/TimerStatus';
import { agendaText, AgendaText } from '../agendaText';
import { fillTemplate } from '../../Localization/fillTemplate';

export type AgendaNotification = NotificationCandidate;

const mailWindowMs = 24 * 3600000;

/**
 * What deserves a browser notification now: a reminder that came due, mail expiring within 24 hours according to a
 * snapshot that is not stale, a gold goal deadline within 24 hours, a repair need from a snapshot that is not stale, and a cooldown that became ready since the previous check. Items that were already
 * ready when the tab opened are not announced, only transitions seen while it is open.
 */
export const notificationsFor = (items: AgendaItem[], now: Date, previousCheck: Date, nameOf: (id?: string) => string, text: AgendaText = agendaText.forLocale('en')): AgendaNotification[] =>
    items.flatMap((item): AgendaNotification[] => {
        const owner = item.characterId ? `${nameOf(item.characterId)} · ` : '';
        const candidate = (occurrence: string | number, title: string, detail: string): AgendaNotification => ({
            key: `${item.key}@${occurrence}`, title, body: `${owner}${detail}`, characterId: item.characterId,
        });
        if (item.type === 'repair') {
            // No time of its own: announced once per equipment snapshot (the detail carries its observation time), never from a stale one.
            return item.state === 'stale' ? [] : [candidate(item.detail, text.items.repairTitle, item.detail)];
        }
        if (!item.at) return [];
        const at = item.at.getTime();
        if (item.type === 'goldGoal') {
            const until = at - now.getTime();
            return until > 0 && until <= mailWindowMs
                ? [candidate(at, text.notifications.goldGoalSoon, `${item.title} · ${formatUntil(item.at, now, text.until)}`)]
                : [];
        }
        if (item.reminder) {
            return item.at <= now ? [candidate(at, text.notifications.reminderDue, item.title)] : [];
        }
        if (item.mail) {
            const until = at - now.getTime();
            return !item.mail.isStale && until > 0 && until <= mailWindowMs
                ? [candidate(at, text.notifications.mailSoon, fillTemplate(text.notifications.mailBody, { until: formatUntil(item.at, now, text.until) }))]
                : [];
        }
        const becameReady = item.timer && !item.timer.heldBySharedGroup && item.timer.status !== TimerStatus.stale
            && item.at <= now && item.at > previousCheck;
        return becameReady ? [candidate(at, text.notifications.cooldownReady, item.title)] : [];
    });
