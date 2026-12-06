// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AgendaTimer } from './Timers/Listing/Listing';
import { Reminder } from './Reminders/Listing/Listing';
import { SectionCompleteness } from '../Accounts/Import/SectionCompleteness';
import { GoldGoalStatus } from '../Goals/Gold/GoldGoalStatus';
import type { GoldGoalProgress } from '../Goals/Gold/Progress/Progress';
import { formatDurability, lowestDurability, observedDurability } from '../Characters/Equipment/Audit/equipmentAudit';
import { defaultRepairThreshold } from '../Characters/Equipment/Audit/equipmentPreferences';
import type { CharacterEquipment } from '../Characters/Roster/Detail/EquipmentQuery';
import { isStale } from '../Design/format';
import { AgendaMailExpiry } from './Mailbox/Expiring/Expiring';
import type { AgendaSentMail } from './Mailbox/Sent/Sent';
import { TimerStatus } from './Timers/TimerStatus';
import { TimerKind } from './Timers/TimerKind';
import { agendaText, AgendaText } from './agendaText';
import { fillTemplate } from '../Localization/fillTemplate';
import { repairQuoteLabel } from '../Characters/Equipment/Audit/repairQuote';

const englishText = (): AgendaText => agendaText.forLocale('en');

export const mailExpiryWindowMs = 24 * 3600000;

export type AgendaState = 'ready' | 'inferred' | 'notReady' | 'unknown' | 'stale' | 'due' | 'upcoming' | 'onTrack' | 'behind';

export interface AgendaItem {
    key: string;
    type: 'timer' | 'reminder' | 'mail' | 'sentMail' | 'tradeWindow' | 'goldGoal' | 'accountGoal' | 'repair';
    characterId?: string;
    ownerIds?: readonly string[];
    stateLabel?: string;
    title: string;
    detail: string;
    /** When the item becomes actionable, or its deadline for a goal; undefined when unknown. */
    at?: Date;
    /** The date of the underlying observation or record, not when the item is due. */
    evidenceAt?: Date;
    state: AgendaState;
    timer?: AgendaTimer;
    reminder?: Reminder;
    mail?: AgendaMailExpiry;
    repairQuoteLabel?: string;
}

const timerKindKeys: Record<TimerKind, keyof AgendaText['timerKinds']> = {
    [TimerKind.professionCooldown]: 'professionCooldown',
    [TimerKind.raidLockout]: 'raidLockout',
    [TimerKind.dungeonLockout]: 'dungeonLockout',
    [TimerKind.other]: 'other',
};

export const timerKindLabel = (text: AgendaText, kind: TimerKind): string => text.timerKinds[timerKindKeys[kind]];

/** The timer kinds in display order with their localized labels. */
export const timerKindOptions = (text: AgendaText): [TimerKind, string][] =>
    (Object.keys(timerKindKeys).map(Number) as TimerKind[]).map(kind => [kind, timerKindLabel(text, kind)]);

const timerStates: Record<TimerStatus, AgendaState> = {
    [TimerStatus.unknown]: 'unknown',
    [TimerStatus.notReady]: 'notReady',
    [TimerStatus.ready]: 'ready',
    [TimerStatus.inferredReady]: 'inferred',
    [TimerStatus.stale]: 'stale',
};

const asDate = (value: Date | string | undefined | null): Date | undefined => value ? new Date(value) : undefined;

/** A reminder is due at the later of its due time and its snooze time. */
export const reminderDueAt = (reminder: Reminder): Date => {
    const due = new Date(reminder.dueAt);
    const snoozed = asDate(reminder.snoozedUntil);
    return snoozed && snoozed > due ? snoozed : due;
};

/** Snapshot-bound wording: the earliest expiry is as of the last import, and what Forever does with expired mail is unverified. */
export const mailExpiryDetail = (expiry: AgendaMailExpiry, text: AgendaText = englishText(), locale?: string): string => [
    fillTemplate(expiry.mailCount === 1 ? text.items.mailOne : text.items.mailMany, { count: expiry.mailCount }),
    expiry.hasCashOnDelivery ? text.items.mailCod : '',
    fillTemplate(text.items.asOf, { when: new Date(expiry.observedAt).toLocaleString(locale) }),
    expiry.completeness === SectionCompleteness.complete ? '' : text.items.mailPartial,
    text.items.mailUnverified,
].filter(Boolean).join(' · ');

const goldGoalStates: Record<GoldGoalStatus, AgendaState> = {
    [GoldGoalStatus.unknown]: 'unknown',
    [GoldGoalStatus.reached]: 'onTrack',
    [GoldGoalStatus.overdue]: 'behind',
    [GoldGoalStatus.noPace]: 'unknown',
    [GoldGoalStatus.onTrack]: 'onTrack',
    [GoldGoalStatus.behind]: 'behind',
    [GoldGoalStatus.projected]: 'unknown',
};

export const toGoldGoalAgendaItems = (goals: GoldGoalProgress[] = [], text: AgendaText = englishText()): AgendaItem[] => goals.flatMap((goal): AgendaItem[] => goal.deadline ? [{
    key: `gold-goal:${goal.goalId}`,
    type: 'goldGoal',
    characterId: goal.characterId?.toString(),
    title: goal.name,
    detail: text.items.goldGoal,
    at: new Date(goal.deadline),
    state: goldGoalStates[goal.status],
}] : []);

const toRepairItem = ({ id, equipment, repairQuote }: CharacterEquipment, threshold: number, now: Date, text: AgendaText, locale?: string): AgendaItem[] => {
    if (!equipment) return [];
    const { observedAt, completeness, slots } = equipment;
    if (!observedAt || completeness === SectionCompleteness.unknown) return [];
    const lowest = lowestDurability(observedDurability(slots));
    if (lowest === undefined || lowest >= threshold) return [];
    const partial = completeness === SectionCompleteness.partial ? text.items.repairPartial : '';
    const quoteLabel = repairQuoteLabel(repairQuote, now, locale);
    return [{
        key: `repair:${id}`,
        type: 'repair',
        characterId: id.toString(),
        title: text.items.repairTitle,
        detail: `${fillTemplate(text.items.repairDetail, { durability: formatDurability(lowest), threshold, when: new Date(observedAt).toLocaleString(locale), partial })} · ${quoteLabel}`,
        repairQuoteLabel: quoteLabel,
        evidenceAt: asDate(observedAt),
        state: isStale(observedAt, now) ? 'stale' : 'due',
    }];
};

export const toAgendaItems = (
    timers: AgendaTimer[],
    reminders: Reminder[],
    now: Date,
    mail: AgendaMailExpiry[] = [],
    equipment: CharacterEquipment[] = [],
    repairThreshold: number = defaultRepairThreshold,
    text: AgendaText = englishText(),
    locale?: string,
): AgendaItem[] => [
    ...timers.map((timer): AgendaItem => ({
        key: `timer:${timer.id}`,
        type: 'timer',
        characterId: timer.characterId.toString(),
        title: timer.label,
        detail: [timerKindLabel(text, timer.kind), timer.sharedGroup ? fillTemplate(text.items.shared, { group: timer.sharedGroup }) : '', timer.heldBySharedGroup ? text.items.held : ''].filter(Boolean).join(' · '),
        at: asDate(timer.effectiveReadyAt),
        evidenceAt: asDate(timer.recordedAt),
        state: timerStates[timer.status],
        timer,
    })),
    ...reminders.filter(reminder => !reminder.completedAt).map((reminder): AgendaItem => {
        const at = reminderDueAt(reminder);
        const snoozed = at > new Date(reminder.dueAt);
        const rule = reminder.recurrence;
        const detail = snoozed ? text.items.reminderSnoozed : text.items.reminder;
        return {
            key: `reminder:${reminder.id}`,
            type: 'reminder',
            characterId: reminder.characterId?.toString(),
            title: reminder.text,
            detail: rule ? `${detail} · ${fillTemplate(text.items.reminderRepeat, { days: rule.intervalDays, time: rule.localTime, zone: rule.timeZoneId })}` : detail,
            at,
            evidenceAt: asDate(reminder.createdAt),
            state: at <= now ? 'due' : 'upcoming',
            reminder,
        };
    }),
    ...mail.map((expiry): AgendaItem => ({
        key: `mail:${expiry.characterId}`,
        type: 'mail',
        characterId: expiry.characterId.toString(),
        title: text.items.mailTitle,
        detail: mailExpiryDetail(expiry, text, locale),
        at: new Date(expiry.earliestExpiresAt),
        evidenceAt: asDate(expiry.observedAt),
        state: expiry.isStale ? 'stale' : 'upcoming',
        mail: expiry,
    })),
    ...equipment.flatMap(character => toRepairItem(character, repairThreshold, now, text, locale)),
];

/** A send time is evidence, not an actionable expiry date. */
export const toSentMailAgendaItems = (mail: AgendaSentMail[], text: AgendaText, locale?: string): AgendaItem[] =>
    mail.map(send => ({
        key: `sent-mail:${send.senderId}:${send.recordId}`,
        type: 'sentMail',
        characterId: send.recipientId.toString(),
        title: text.items.sentMailTitle,
        detail: `${fillTemplate(text.items.sentMailTime, { when: new Date(send.sentAt).toLocaleString(locale) })} · ${text.items.sentMailExpiryUnknown}`,
        state: 'unknown',
    }));

export interface AgendaGroup {
    key: string;
    title: string;
    items: AgendaItem[];
}

const byTime = (left: AgendaItem, right: AgendaItem) => (left.at?.getTime() ?? Number.MAX_SAFE_INTEGER) - (right.at?.getTime() ?? Number.MAX_SAFE_INTEGER);

type TimeBucket = keyof AgendaText['buckets'];

const timeBucket = (item: AgendaItem, now: Date): TimeBucket => {
    if (item.state === 'stale') return 'unknown';
    if (item.type === 'repair') return 'now';
    if (!item.at) return 'unknown';
    if (item.state === 'unknown' && item.type !== 'goldGoal') return 'unknown';
    const hours = (item.at.getTime() - now.getTime()) / 3600000;
    if (hours <= 0) return 'now';
    if (hours <= 24) return 'next24';
    if (hours <= 168) return 'next7';
    return 'later';
};

const timeOrder: TimeBucket[] = ['now', 'next24', 'next7', 'later', 'unknown'];

export const groupByTime = (items: AgendaItem[], now: Date, text: AgendaText = englishText()): AgendaGroup[] =>
    timeOrder
        .map(bucket => ({ key: bucket, title: text.buckets[bucket], items: items.filter(item => timeBucket(item, now) === bucket).sort(byTime) }))
        .filter(group => group.items.length > 0);

const ownersOf = (item: AgendaItem): readonly string[] =>
    item.ownerIds ?? (item.characterId ? [item.characterId] : []);

export const groupByCharacter = (items: AgendaItem[], nameOf: (id?: string) => string): AgendaGroup[] => {
    const groups = new Map<string, AgendaGroup>();
    for (const item of items) {
        const owners = ownersOf(item);
        const key = [...owners].sort().join(',') || 'account';
        const group = groups.get(key);
        if (group) group.items.push(item);
        else groups.set(key, { key, title: owners.length > 0 ? owners.map(nameOf).join(', ') : nameOf(), items: [item] });
    }
    return [...groups.values()]
        .map(group => ({ ...group, items: group.items.sort(byTime) }))
        .sort((left, right) => left.title.localeCompare(right.title));
};

/** "in 3h 20m" for a future instant, "3h ago" for a past one. */
export const formatUntil = (at: Date | undefined, now: Date, text: AgendaText['until'] = englishText().until): string => {
    if (!at) return text.unknown;
    const seconds = Math.round((at.getTime() - now.getTime()) / 1000);
    const magnitude = Math.abs(seconds);
    const days = Math.floor(magnitude / 86400);
    const hours = Math.floor((magnitude % 86400) / 3600);
    const minutes = Math.floor((magnitude % 3600) / 60);
    const value = days > 0 ? fillTemplate(text.daysHours, { days, hours }) : hours > 0 ? fillTemplate(text.hoursMinutes, { hours, minutes }) : fillTemplate(text.minutes, { minutes });
    return fillTemplate(seconds >= 0 ? text.future : text.past, { value });
};
