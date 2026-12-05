// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { downloadCalendarLines, escapeText, utcDateTime } from '../../Design/icsCalendar';
import type { Week, WeekItem } from './weekItems';

const eventLines = (item: WeekItem, owner: string, stamp: Date): string[] => [
    'BEGIN:VEVENT',
    `UID:${item.uid}`,
    `DTSTAMP:${utcDateTime(stamp)}`,
    `DTSTART:${utcDateTime(item.at)}`,
    `SUMMARY:${escapeText(`${item.unverified ? '[Unverified] ' : ''}${item.title}`)}`,
    `DESCRIPTION:${escapeText(`${item.sourceLabel} · ${item.statusLabel} · ${owner}`)}`,
    ...(item.cancelled ? ['STATUS:CANCELLED'] : []),
    'END:VEVENT',
];

/** Download a local snapshot of the visible week. A raid plan shown under several characters is exported once. */
export const downloadWeekCalendar = (week: Week, stamp: Date): void => {
    const seen = new Set<string>();
    const events = week.days.flatMap(day => day.groups.flatMap(group => group.items.map(item => ({ item, owner: group.title }))))
        .filter(({ item }) => !seen.has(item.uid) && !!seen.add(item.uid));
    downloadCalendarLines([
        'BEGIN:VCALENDAR',
        'VERSION:2.0',
        'PRODID:-//Forever Atlas//Agenda Week//EN',
        ...events.flatMap(({ item, owner }) => eventLines(item, owner, stamp)),
        'END:VCALENDAR',
    ], 'forever-atlas-week.ics');
};
