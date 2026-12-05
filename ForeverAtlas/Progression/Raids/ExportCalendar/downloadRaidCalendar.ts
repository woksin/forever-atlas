// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RaidPlan } from '../Plans/Plans';

const encoder = new TextEncoder();

const utcDateTime = (value: Date | string): string =>
    new Date(value).toISOString().slice(0, 19).replace(/[-:]/g, '') + 'Z';

const escapeText = (value: string): string => {
    const escaped = value.replace(/\\/g, '\\\\').replace(/\r\n?|[\n\u0085\u2028\u2029]/g, '\\n').replace(/[;,]/g, '\\$&');
    return Array.from(escaped).filter(character => {
        const code = character.charCodeAt(0);
        return code === 9 || (code >= 32 && (code < 127 || code >= 160));
    }).join('');
};

const foldContentLine = (line: string): string => {
    let folded = '';
    let bytes = 0;
    // Count the continuation space and keep each UTF-8 character intact.
    for (const character of line) {
        const length = encoder.encode(character).length;
        if (bytes + length > 75) {
            folded += '\r\n ';
            bytes = 1;
        }
        folded += character;
        bytes += length;
    }
    return folded;
};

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
    const calendar = lines.map(foldContentLine).join('\r\n') + '\r\n';
    const file = new Blob([calendar], { type: 'text/calendar;charset=utf-8' });
    const link = document.createElement('a');
    const url = URL.createObjectURL(file);
    link.href = url;
    link.download = isDemo ? 'forever-atlas-demo-raids.ics' : 'forever-atlas-raids.ics';
    try {
        document.body.append(link);
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};
