// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatRelative } from '../../../Design/format.ts';
import { escapeText, utcDateTime } from '../../../Design/icsCalendar.ts';
import { fillTemplate } from '../../../Localization/fillTemplate.ts';
import type { agendaCalendarText } from './agendaCalendarText';

export type CalendarText = ReturnType<typeof agendaCalendarText.forLocale>;
export type CalendarKind = keyof CalendarText['kinds'];

export interface CalendarEntry {
    kind: CalendarKind;
    id: string;
    start: string;
    end?: string;
    source: string;
    evidenceAt?: Date;
    stale?: boolean;
    tentative?: boolean;
}

interface ExportOptions {
    selected: ReadonlySet<CalendarKind>;
    workspaceId: string;
    stamp: Date;
    text: CalendarText;
    staleLabel: string;
    locale?: string;
}

/** A local snapshot: only app-owned copy and opaque identities cross into the file. */
export const agendaCalendarLines = (entries: readonly CalendarEntry[], options: ExportOptions): string[] => {
    const { selected, workspaceId, stamp, text, staleLabel, locale } = options;
    const seen = new Set<string>();
    const events = entries.filter(entry => selected.has(entry.kind)).flatMap(entry => {
        const uid = `${encodeURIComponent(workspaceId)}-${entry.kind}-${encodeURIComponent(entry.id)}@forever-atlas`;
        if (seen.has(uid)) return [];
        seen.add(uid);
        const source = entry.evidenceAt ? fillTemplate(entry.source, { age: formatRelative(entry.evidenceAt, stamp, locale) }) : entry.source;
        return [
            'BEGIN:VEVENT',
            `UID:${uid}`,
            `DTSTAMP:${utcDateTime(stamp)}`,
            `DTSTART:${entry.start}`,
            ...(entry.end && entry.end > entry.start ? [`DTEND:${entry.end}`] : []),
            `SUMMARY:${escapeText(text.summaries[entry.kind])}`,
            `DESCRIPTION:${escapeText(entry.stale ? `${source} · ${staleLabel}` : source)}`,
            ...(entry.tentative ? ['STATUS:TENTATIVE'] : []),
            'END:VEVENT',
        ];
    });
    return ['BEGIN:VCALENDAR', 'VERSION:2.0', 'PRODID:-//Forever Atlas//Agenda Calendar//EN', ...events, 'END:VCALENDAR'];
};
