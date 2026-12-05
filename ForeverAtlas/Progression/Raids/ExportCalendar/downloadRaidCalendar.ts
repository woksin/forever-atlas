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

interface RaidCalendarSelection {
    workspaceKey: string;
    plans: readonly RaidPlan[];
    resets: readonly Date[];
    isDemo: boolean;
    resetSummary: string;
    stamp: Date;
}

const resetLines = (at: Date, selection: RaidCalendarSelection): string[] => {
    const start = utcDateTime(at);
    // A reset is an instant, not a duration or a recurring schedule. Do not include imported free text or a roster.
    return [
        'BEGIN:VEVENT',
        `UID:${selection.workspaceKey}-reset-${start}@forever-atlas`,
        `DTSTAMP:${utcDateTime(selection.stamp)}`,
        `DTSTART:${start}`,
        `SUMMARY:${escapeText(selection.isDemo ? `[Demo] ${selection.resetSummary}` : selection.resetSummary)}`,
        'TRANSP:TRANSPARENT',
        'END:VEVENT',
    ];
};

/** Download a local snapshot of selected raid plans and observed resets from one workspace. */
export const downloadRaidCalendar = (selection: RaidCalendarSelection): void => {
    const { plans, resets, workspaceKey, isDemo, stamp } = selection;
    const plannedEvents = plans.filter(plan => plan.workspaceId.toString() === workspaceKey).flatMap(plan => eventLines(plan, isDemo));
    const resetEvents = resets.filter(at => at > stamp).flatMap(at => resetLines(at, selection));
    if (!plannedEvents.length && !resetEvents.length) throw new Error('No current calendar selection');
    downloadCalendarLines([
        'BEGIN:VCALENDAR',
        'VERSION:2.0',
        'PRODID:-//Forever Atlas//Raid Plans//EN',
        ...plannedEvents,
        ...resetEvents,
        'END:VCALENDAR',
    ], isDemo ? 'forever-atlas-demo-raids.ics' : 'forever-atlas-raids.ics');
};
