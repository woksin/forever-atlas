// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RaidPlan } from '../Plans/Plans';
import { downloadCalendarLines, escapeText, utcDateTime } from '../../../Design/icsCalendar';

const eventLines = (plan: RaidPlan, isDemo: boolean): string[] => {
    const lastReschedule = plan.history[plan.history.length - 1];
    const revisedAt = plan.cancelledAt ?? lastReschedule?.replacedAt ?? plan.createdAt;
    const sequence = plan.history.length + (plan.cancelled ? 1 : 0);
    return [
        'BEGIN:VEVENT',
        `UID:${plan.workspaceId.toString()}-${plan.id.toString()}@forever-atlas`,
        `DTSTAMP:${utcDateTime(revisedAt)}`,
        `DTSTART:${utcDateTime(plan.plannedAt)}`,
        `SEQUENCE:${sequence}`,
        `SUMMARY:${escapeText(isDemo ? `[Demo] ${plan.contentName}` : plan.contentName)}`,
        ...(plan.cancelled ? ['STATUS:CANCELLED'] : []),
        'END:VEVENT',
    ];
};

/** Download a local snapshot of the selected raid plans. */
export const downloadRaidCalendar = (plans: readonly RaidPlan[], isDemo: boolean): void => {
    const lines = [
        'BEGIN:VCALENDAR',
        'VERSION:2.0',
        'PRODID:-//Forever Atlas//Raid Plans//EN',
        ...plans.flatMap(plan => eventLines(plan, isDemo)),
        'END:VCALENDAR',
    ];
    downloadCalendarLines(lines, isDemo ? 'forever-atlas-demo-raids.ics' : 'forever-atlas-raids.ics');
};
