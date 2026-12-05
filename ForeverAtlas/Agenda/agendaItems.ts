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
import { TimerStatus } from './Timers/TimerStatus';
import { TimerKind } from './Timers/TimerKind';

export type AgendaState = 'ready' | 'inferred' | 'notReady' | 'unknown' | 'stale' | 'due' | 'upcoming' | 'onTrack' | 'behind';

export interface AgendaItem {
    key: string;
    type: 'timer' | 'reminder' | 'mail' | 'goldGoal' | 'repair';
    characterId?: string;
    title: string;
    detail: string;
    /** When the item becomes actionable; undefined when unknown. */
    at?: Date;
    state: AgendaState;
    timer?: AgendaTimer;
    reminder?: Reminder;
    mail?: AgendaMailExpiry;
}

export const timerKindLabels: Record<TimerKind, string> = {
    [TimerKind.professionCooldown]: 'Profession cooldown',
    [TimerKind.raidLockout]: 'Raid lockout',
    [TimerKind.dungeonLockout]: 'Dungeon lockout',
    [TimerKind.other]: 'Timer',
};

export const stateLabels: Record<AgendaState, string> = {
    ready: 'Ready',
    inferred: 'Ready (inferred)',
    notReady: 'Not ready',
    unknown: 'Unknown',
    stale: 'Stale',
    due: 'Due',
    upcoming: 'Upcoming',
    onTrack: 'On track',
    behind: 'Behind',
};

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
export const mailExpiryDetail = (expiry: AgendaMailExpiry): string => [
    `${expiry.mailCount} ${expiry.mailCount === 1 ? 'mail' : 'mails'} with attachments or money`,
    expiry.hasCashOnDelivery ? 'includes cash on delivery' : '',
    `as of ${new Date(expiry.observedAt).toLocaleString()}`,
    expiry.completeness === SectionCompleteness.complete ? '' : 'partial snapshot, later expiries may be missing',
    'returned-to-sender behaviour on Forever is unverified',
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

export const toGoldGoalAgendaItems = (goals: GoldGoalProgress[] = []): AgendaItem[] => goals.flatMap((goal): AgendaItem[] => goal.deadline ? [{
    key: `gold-goal:${goal.goalId}`,
    type: 'goldGoal',
    characterId: goal.characterId?.toString(),
    title: goal.name,
    detail: 'Gold goal deadline · status from observed gold and ledger pace',
    at: new Date(goal.deadline),
    state: goldGoalStates[goal.status],
}] : []);

const toRepairItem = ({ id, equipment }: CharacterEquipment, threshold: number, now: Date): AgendaItem[] => {
    const { observedAt, completeness, slots } = equipment;
    if (!observedAt || completeness === SectionCompleteness.unknown) return [];
    const lowest = lowestDurability(observedDurability(slots));
    if (lowest === undefined || lowest >= threshold) return [];
    const partial = completeness === SectionCompleteness.partial ? ' · partial snapshot' : '';
    return [{
        key: `repair:${id}`,
        type: 'repair',
        characterId: id.toString(),
        title: 'Repair needed',
        detail: `${formatDurability(lowest)} lowest observed durability · below ${threshold}% preference · as of ${new Date(observedAt).toLocaleString()}${partial}`,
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
): AgendaItem[] => [
    ...timers.map((timer): AgendaItem => ({
        key: `timer:${timer.id}`,
        type: 'timer',
        characterId: timer.characterId.toString(),
        title: timer.label,
        detail: [timerKindLabels[timer.kind], timer.sharedGroup ? `shared: ${timer.sharedGroup}` : '', timer.heldBySharedGroup ? 'held by another timer in the group' : ''].filter(Boolean).join(' · '),
        at: asDate(timer.effectiveReadyAt),
        state: timerStates[timer.status],
        timer,
    })),
    ...reminders.filter(reminder => !reminder.completedAt).map((reminder): AgendaItem => {
        const at = reminderDueAt(reminder);
        return {
            key: `reminder:${reminder.id}`,
            type: 'reminder',
            characterId: reminder.characterId?.toString(),
            title: reminder.text,
            detail: reminder.snoozedUntil && new Date(reminder.snoozedUntil) > new Date(reminder.dueAt) ? 'Reminder · snoozed' : 'Reminder',
            at,
            state: at <= now ? 'due' : 'upcoming',
            reminder,
        };
    }),
    ...mail.map((expiry): AgendaItem => ({
        key: `mail:${expiry.characterId}`,
        type: 'mail',
        characterId: expiry.characterId.toString(),
        title: 'Mail expires',
        detail: mailExpiryDetail(expiry),
        at: new Date(expiry.earliestExpiresAt),
        state: expiry.isStale ? 'stale' : 'upcoming',
        mail: expiry,
    })),
    ...equipment.flatMap(character => toRepairItem(character, repairThreshold, now)),
];

export interface AgendaGroup {
    key: string;
    title: string;
    items: AgendaItem[];
}

const byTime = (left: AgendaItem, right: AgendaItem) => (left.at?.getTime() ?? Number.MAX_SAFE_INTEGER) - (right.at?.getTime() ?? Number.MAX_SAFE_INTEGER);

const timeBucket = (item: AgendaItem, now: Date): string => {
    if (item.state === 'stale') return 'Unknown or stale';
    if (item.type === 'repair') return 'Now';
    if (!item.at) return 'Unknown or stale';
    if (item.state === 'unknown' && item.type !== 'goldGoal') return 'Unknown or stale';
    const hours = (item.at.getTime() - now.getTime()) / 3600000;
    if (hours <= 0) return 'Now';
    if (hours <= 24) return 'Next 24 hours';
    if (hours <= 168) return 'Next 7 days';
    return 'Later';
};

const timeOrder = ['Now', 'Next 24 hours', 'Next 7 days', 'Later', 'Unknown or stale'];

export const groupByTime = (items: AgendaItem[], now: Date): AgendaGroup[] =>
    timeOrder
        .map(title => ({ key: title, title, items: items.filter(item => timeBucket(item, now) === title).sort(byTime) }))
        .filter(group => group.items.length > 0);

export const groupByCharacter = (items: AgendaItem[], nameOf: (id?: string) => string): AgendaGroup[] => {
    const groups = new Map<string, AgendaItem[]>();
    for (const item of items) groups.set(item.characterId ?? '', [...(groups.get(item.characterId ?? '') ?? []), item]);
    return [...groups.entries()]
        .map(([id, grouped]) => ({ key: id || 'account', title: nameOf(id || undefined), items: grouped.sort(byTime) }))
        .sort((left, right) => left.title.localeCompare(right.title));
};

/** "in 3h 20m" for a future instant, "3h ago" for a past one. */
export const formatUntil = (at: Date | undefined, now: Date): string => {
    if (!at) return 'Unknown';
    const seconds = Math.round((at.getTime() - now.getTime()) / 1000);
    const magnitude = Math.abs(seconds);
    const days = Math.floor(magnitude / 86400);
    const hours = Math.floor((magnitude % 86400) / 3600);
    const minutes = Math.floor((magnitude % 3600) / 60);
    const text = days > 0 ? `${days}d ${hours}h` : hours > 0 ? `${hours}h ${minutes}m` : `${minutes}m`;
    return seconds >= 0 ? `in ${text}` : `${text} ago`;
};
