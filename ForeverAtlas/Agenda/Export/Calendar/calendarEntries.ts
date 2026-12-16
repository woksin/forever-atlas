// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { isOlderThanLimit } from '../../../Design/evidence.ts';
import { utcDateTime } from '../../../Design/icsCalendar.ts';
import { fillTemplate } from '../../../Localization/fillTemplate.ts';
import type { AgendaItem } from '../../agendaItems';
import type { AgendaText } from '../../agendaText';
import type { PrepWindow } from '../../EventPrep/Listing/Listing';
import { prepDueAt, prepEndsAt } from '../../EventPrep/Listing/prepWindowDates.ts';
import type { RegionalReset } from '../../Resets/Upcoming/Upcoming';
import { weeklyResetForCharacter } from '../../Resets/weeklyResetForCharacter.ts';
import type { AgendaTimer } from '../../Timers/Listing/Listing';
import { TimerKind } from '../../Timers/TimerKind.ts';
import { TimerSource } from '../../Timers/TimerSource.ts';
import { floatingDateTime } from '../../Week/weekPlan.ts';
import type { WeekBlock } from '../../WeekPlan/Listing/Listing';
import type { CalendarEntry, CalendarText } from './agendaCalendar';

export interface CalendarSnapshot {
    workspaceId: string;
    regions: ReadonlyMap<string, string>;
    resets: readonly RegionalReset[];
    items: readonly AgendaItem[];
    blocks: readonly WeekBlock[];
    windows: readonly PrepWindow[];
    now: Date;
}

const timerSource = (timer: AgendaTimer, text: AgendaText): string => {
    if (timer.source === TimerSource.observed) {
        return fillTemplate(text.row.observedBy, { provenance: text.row.defaultProvenance, when: '{age}' });
    }
    const source = timer.isProfessionRecord ? text.row.recordedInProfessions : text.row.enteredByHand;
    return fillTemplate(source, { when: '{age}' });
};

interface Mapping {
    snapshot: CalendarSnapshot;
    text: CalendarText;
    agenda: AgendaText;
}

const timerCalendarKinds = {
    [TimerKind.professionCooldown]: 'cooldown',
    [TimerKind.raidLockout]: 'lockout',
    [TimerKind.dungeonLockout]: 'lockout',
    [TimerKind.other]: undefined,
} as const;

const estimatedReset = ({ kind, source, characterId }: AgendaTimer, { regions, resets }: CalendarSnapshot) =>
    kind === TimerKind.raidLockout && source === TimerSource.observed
        ? weeklyResetForCharacter(String(characterId), regions, resets)?.nextAt
        : undefined;

const calendarTimer = (item: AgendaItem, timer: AgendaTimer, { snapshot, text, agenda }: Mapping): CalendarEntry[] => {
    const kind = timerCalendarKinds[timer.kind];
    if (!kind || timer.supersededByObserved) return [];
    const reset = item.at ? undefined : estimatedReset(timer, snapshot);
    const at = item.at ?? reset;
    if (!at) return [];
    const inferred = item.state === 'inferred' ? agenda.states.inferred : '';
    const source = [timerSource(timer, agenda), reset ? text.resetEstimate : '', inferred].filter(Boolean).join(' · ');
    const datedEvidenceIsOld = item.evidenceAt && isOlderThanLimit(item.evidenceAt, snapshot.now, 'recordedTimer');
    return [{ kind, id: String(timer.id), start: utcDateTime(at), source, evidenceAt: item.evidenceAt,
        stale: item.state === 'stale' || Boolean(reset && datedEvidenceIsOld), tentative: Boolean(reset) }];
};

const owns = (row: { workspaceId: unknown; characterId?: unknown }, { workspaceId, regions }: CalendarSnapshot): boolean =>
    String(row.workspaceId) === workspaceId && (row.characterId == null || regions.has(String(row.characterId)));

const calendarItem = (item: AgendaItem, mapping: Mapping): CalendarEntry[] => {
    const { timer, reminder, mail, at, evidenceAt } = item;
    const row = timer ?? reminder ?? mail;
    if (!row || !owns(row, mapping.snapshot)) return [];
    if (timer) return calendarTimer(item, timer, mapping);
    if (!at) return [];
    const { text, agenda } = mapping;
    const start = utcDateTime(at);
    if (reminder) return [{ kind: 'reminder', id: String(reminder.id), start, source: text.reminderSource, evidenceAt }];
    return mail ? [{ kind: 'mail', id: String(mail.characterId), start, source: `${text.mailSource} · ${agenda.items.mailUnverified}`, evidenceAt, stale: mail.isStale }] : [];
};

/** Only accepted blocks have a persisted identity. Their start/end remain local wall-clock times. */
const calendarBlock = (block: WeekBlock, text: CalendarText): CalendarEntry => ({
    kind: 'block',
    id: String(block.id),
    start: floatingDateTime(block.day, block.startMinute),
    end: floatingDateTime(block.day, block.startMinute + block.minutes),
    source: text.blockSource,
    evidenceAt: new Date(block.placedAt),
    tentative: true,
});

const calendarPrep = (window: PrepWindow, now: Date, text: CalendarText): CalendarEntry => {
    const { calendar } = window.details;
    return {
        kind: 'prep',
        id: String(window.id),
        start: utcDateTime(new Date(prepDueAt(window))),
        end: utcDateTime(new Date(prepEndsAt(window))),
        source: calendar ? text.prepObserved : text.prepManual,
        evidenceAt: calendar ? new Date(calendar.observedAt) : undefined,
        stale: calendar && isOlderThanLimit(calendar.observedAt, now),
        tentative: !!calendar,
    };
};

/** Prep windows arrive from the book for this workspace; the other rows carry their workspace explicitly. */
export const calendarEntries = (snapshot: CalendarSnapshot, text: CalendarText, agenda: AgendaText): CalendarEntry[] => [
    ...snapshot.items.flatMap(item => calendarItem(item, { snapshot, text, agenda })),
    ...snapshot.blocks.filter(block => owns(block, snapshot)).map(block => calendarBlock(block, text)),
    ...snapshot.windows.filter(window => prepEndsAt(window) > snapshot.now.getTime()).map(window => calendarPrep(window, snapshot.now, text)),
];
