// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RegionalReset } from '../Resets/Upcoming/Upcoming';
import type { RaidPlan } from '../../Progression/Raids/Plans/Plans';
import { TimerSource } from '../Timers/TimerSource';
import { AgendaItem, timerKindLabel } from '../agendaItems';
import { agendaText, AgendaText } from '../agendaText';
import { fillTemplate } from '../../Localization/fillTemplate';

const englishText = (): AgendaText => agendaText.forLocale('en');

/** One read-only entry of the week. Status text is the owning feature's own wording; nothing is inferred here. */
export interface WeekItem {
    key: string;
    /** Stable calendar identity; the same raid plan keeps the UID the raid export uses. */
    uid: string;
    sourceLabel: string;
    title: string;
    at: Date;
    statusLabel: string;
    statusTone: 'success' | 'info' | 'default' | 'warning' | 'error';
    /** Cancelled raid plans stay visible, struck through. */
    cancelled?: boolean;
    raidPlanId?: string;
    /** A reset that comes from the unverified placeholder schedule. */
    unverified?: boolean;
    ownerKey: string;
    ownerTitle: string;
}

export interface WeekDay {
    date: string;
    groups: { key: string; title: string; items: WeekItem[] }[];
}

export interface Week {
    days: WeekDay[];
    /** Items whose time is before the first day; they are not placed in the week. */
    earlier: WeekItem[];
    /** Timers and resets without a known time. */
    unknown: { key: string; sourceLabel: string; title: string; statusLabel: string; ownerTitle: string }[];
}

const toneOf: Record<string, WeekItem['statusTone']> = {
    ready: 'success', inferred: 'info', notReady: 'default', unknown: 'default', stale: 'warning', due: 'error', upcoming: 'default',
    onTrack: 'success', behind: 'warning',
};

export const isValidZone = (timeZone: string): boolean => {
    try {
        new Intl.DateTimeFormat('en-US', { timeZone });
        return timeZone.trim().length > 0;
    } catch {
        return false;
    }
};

/** The calendar date (yyyy-mm-dd) of a UTC instant in a zone. Working from instants keeps DST days correct. */
export const dateInZone = (at: Date, timeZone: string): string => {
    const parts = new Intl.DateTimeFormat('en-US', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(at);
    const part = (type: string) => parts.find(p => p.type === type)!.value;
    return `${part('year')}-${part('month')}-${part('day')}`;
};

/** Seven consecutive calendar dates starting at the given yyyy-mm-dd date. Plain calendar arithmetic, no clock offsets. */
export const weekDates = (startDate: string): string[] => {
    const [year, month, day] = startDate.split('-').map(Number);
    return Array.from({ length: 7 }, (_, index) => new Date(Date.UTC(year, month - 1, day + index)).toISOString().slice(0, 10));
};

const sourceLabelOf = (item: AgendaItem, text: AgendaText): string => {
    if (item.timer) return `${timerKindLabel(text, item.timer.kind)}${item.timer.source === TimerSource.observed ? text.week.sources.observedSuffix : ''}`;
    if (item.type === 'mail' || item.type === 'sentMail') return text.week.sources.mail;
    if (item.type === 'tradeWindow') return text.week.sources.tradeWindow;
    if (item.type === 'goldGoal') return text.week.sources.goldGoal;
    if (item.type === 'repair') return text.week.sources.repair;
    return text.week.sources.reminder;
};

const statusLabelOf = (item: AgendaItem, text: AgendaText, locale?: string): string => {
    const state = text.states[item.state];
    if (item.mail) return fillTemplate(text.week.status.asOf, { state, when: new Date(item.mail.observedAt).toLocaleString(locale) });
    if (item.type === 'sentMail' || item.type === 'tradeWindow') return item.detail;
    return item.type === 'repair' ? fillTemplate(text.week.status.detail, { state, detail: item.detail }) : state;
};

const fromAgenda = (item: AgendaItem, nameOf: (id?: string) => string, text: AgendaText, locale?: string): WeekItem | undefined => item.at && {
    key: item.key,
    uid: item.key,
    sourceLabel: sourceLabelOf(item, text),
    title: item.title,
    at: item.at,
    statusLabel: statusLabelOf(item, text, locale),
    statusTone: toneOf[item.state],
    ownerKey: item.characterId ?? 'account',
    ownerTitle: nameOf(item.characterId),
};

const fromReset = (reset: RegionalReset, when: Date, which: string, text: AgendaText): WeekItem => ({
    key: `reset:${reset.region}:${reset.key}:${which}`,
    uid: `reset:${reset.region}:${reset.key}:${when.toISOString()}`,
    sourceLabel: text.week.sources.reset,
    title: `${reset.label} (${reset.region})`,
    at: when,
    statusLabel: reset.isVerified ? text.week.status.verified : text.week.status.unverified,
    statusTone: reset.isVerified ? 'success' : 'warning',
    unverified: !reset.isVerified,
    ownerKey: `region:${reset.region}`,
    ownerTitle: fillTemplate(text.week.regionalOwner, { region: reset.region.toString() }),
});

const fromRaid = (plan: RaidPlan, nameOf: (id?: string) => string, text: AgendaText): WeekItem[] => {
    const characters = [...plan.characters].map(character => character.toString());
    return (characters.length > 0 ? characters : [undefined]).map(character => ({
        key: `raid:${plan.id}:${character ?? 'account'}`,
        uid: `${plan.workspaceId}-${plan.id}@forever-atlas`,
        sourceLabel: text.week.sources.raid,
        title: plan.contentName,
        at: new Date(plan.plannedAt),
        statusLabel: plan.cancelled ? text.week.status.cancelled : text.week.status.planned,
        statusTone: plan.cancelled ? 'default' : 'info',
        cancelled: plan.cancelled,
        raidPlanId: plan.id.toString(),
        ownerKey: character ?? 'account',
        ownerTitle: nameOf(character),
    }));
};

/**
 * Lays the existing agenda sources over seven calendar days of a zone. Resets contribute only the occurrences the
 * reset feature reports (its next and previous instants), so a daily reset is not repeated across the week.
 */
export const buildWeek = (
    startDate: string,
    timeZone: string,
    agenda: AgendaItem[],
    resets: RegionalReset[],
    raids: readonly RaidPlan[],
    nameOf: (id?: string) => string,
    text: AgendaText = englishText(),
    locale?: string,
    goalDeadlines: readonly WeekItem[] = [],
): Week => {
    const dates = weekDates(startDate);
    const unknown: Week['unknown'] = agenda
        .filter(item => !item.at)
        .map(item => ({ key: item.key, sourceLabel: sourceLabelOf(item, text), title: item.title, statusLabel: statusLabelOf(item, text, locale), ownerTitle: nameOf(item.characterId) }));
    for (const reset of resets) {
        if (!reset.nextAt) unknown.push({ key: `reset:${reset.region}:${reset.key}`, sourceLabel: text.week.sources.reset, title: `${reset.label} (${reset.region})`, statusLabel: reset.isVerified ? text.week.status.verified : text.week.status.unverified, ownerTitle: fillTemplate(text.week.regionalOwner, { region: reset.region.toString() }) });
    }

    const items: WeekItem[] = [
        ...goalDeadlines,
        ...agenda.map(item => fromAgenda(item, nameOf, text, locale)).filter((item): item is WeekItem => !!item),
        ...resets.flatMap(reset => [
            ...(reset.previousAt ? [fromReset(reset, new Date(reset.previousAt), 'previous', text)] : []),
            ...(reset.nextAt ? [fromReset(reset, new Date(reset.nextAt), 'next', text)] : []),
        ]),
        ...raids.flatMap(plan => fromRaid(plan, nameOf, text)),
    ].sort((left, right) => left.at.getTime() - right.at.getTime());

    const days: WeekDay[] = dates.map(date => {
        const groups = new Map<string, { key: string; title: string; items: WeekItem[] }>();
        for (const item of items.filter(candidate => dateInZone(candidate.at, timeZone) === date)) {
            const group = groups.get(item.ownerKey) ?? { key: item.ownerKey, title: item.ownerTitle, items: [] };
            group.items.push(item);
            groups.set(item.ownerKey, group);
        }
        return { date, groups: [...groups.values()].sort((a, b) => a.title.localeCompare(b.title)) };
    });
    const earlier = items.filter(item => dateInZone(item.at, timeZone) < dates[0]);
    return { days, earlier, unknown };
};
