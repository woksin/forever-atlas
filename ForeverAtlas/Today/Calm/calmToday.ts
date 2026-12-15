// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const defaultCalmLimit = 5;
export const minCalmLimit = 1;
export const maxCalmLimit = 20;

/** Notifications per day that calm mode lets through. */
export const calmNotificationCap = 5;

const mailWindowMs = 24 * 3600000;

export type CalmHiddenReason = 'beyondLimit' | 'blocked' | 'superseded';

interface CalmActivity {
    key: string;
    kind: string;
    rank: number;
    eligibility: string;
    supersededByKey?: string | null;
    deadline?: Date | string | null;
}

export interface CalmSelection<T> {
    visible: T[];
    hidden: { activity: T; reason: CalmHiddenReason }[];
}

export const clampCalmLimit = (value: number) =>
    Number.isInteger(value) ? Math.min(maxCalmLimit, Math.max(minCalmLimit, value)) : defaultCalmLimit;

/** A due reminder (the advice only lists reminders that are due) or mail that expires within 24 hours is never hidden. */
export const isAlwaysKept = (activity: CalmActivity, now: Date) => {
    if (activity.kind === 'reminder') return true;
    if (activity.kind !== 'mail-collection' || !activity.deadline) return false;
    return new Date(activity.deadline).getTime() - now.getTime() <= mailWindowMs;
};

/**
 * Chooses what calm mode shows. Order is fixed: always-kept items first, then the rest by the advice's rank
 * (key breaks ties), so the list does not reshuffle. Blocked and superseded rows are hidden with their own reason.
 * The limit counts every shown item, but always-kept items are shown even when they exceed it. Nothing is removed from the advice.
 */
export const selectCalmToday = <T extends CalmActivity>(activities: readonly T[], limit: number, now: Date): CalmSelection<T> => {
    const byRank = (left: T, right: T) => left.rank - right.rank || left.key.localeCompare(right.key);
    const kept = activities.filter(activity => isAlwaysKept(activity, now)).sort(byRank);
    const others = activities.filter(activity => !isAlwaysKept(activity, now)).sort(byRank);
    const hidden: CalmSelection<T>['hidden'] = [];
    const visible = [...kept];
    for (const activity of others) {
        if (activity.eligibility === 'blocked') hidden.push({ activity, reason: 'blocked' });
        else if (activity.supersededByKey) hidden.push({ activity, reason: 'superseded' });
        else if (visible.length < clampCalmLimit(limit)) visible.push(activity);
        else hidden.push({ activity, reason: 'beyondLimit' });
    }
    return { visible, hidden };
};

/** Alert candidate keys of reminders the player set look like `reminder:<id>@<occurrence>`. */
export const isPlayerReminderAlert = (candidateKey: string) => candidateKey.startsWith('reminder:');

/** Calm mode lets only the player's own reminders notify, and only while the day's cap has room. Mail and the rest stay on Today and the agenda. */
export const calmAlertAllowance = (keys: readonly string[], sentToday: number, cap: number = calmNotificationCap) =>
    keys.filter(isPlayerReminderAlert).slice(0, Math.max(0, cap - sentToday));
