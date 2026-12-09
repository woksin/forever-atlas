// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { PlayWindow as WeeklyWindow } from '../../../Agenda/PlayWindows/PlayWindowRules';
import type { LevelingTargetOutlook } from './useTargetOutlooks';

const dayMinutes = 24 * 60;
const daysPerWeek = 7;

export type TargetStatus = 'observedReached' | 'notEnoughData' | 'deadlinePassed' | 'slipping' | 'atRisk' | 'onTrack' | 'noWindows';

type Range = { fast: number; slow: number };

const range = (minimum: number | null | undefined, maximum: number | null | undefined, saving = 0): Range | undefined =>
    minimum != null && maximum != null ? { fast: Math.max(0, minimum - saving), slow: maximum } : undefined;

const statusOf = (target: LevelingTargetOutlook, minutesLeft: number, played?: Range, calendar?: Range, available?: number): TargetStatus => {
    if (target.character.level != null && target.character.level >= target.target.level) return 'observedReached';
    if (target.character.level == null || (!played && !calendar)) return 'notEnoughData';
    if (minutesLeft <= 0) return 'deadlinePassed';

    const bounds = [
        ...(calendar ? [{ range: calendar, capacity: minutesLeft * 60 }] : []),
        ...(played && available != null ? [{ range: played, capacity: available * 60 }] : []),
    ];
    if (bounds.some(({ range, capacity }) => range.fast > capacity)) return 'slipping';
    if (bounds.some(({ range, capacity }) => range.slow > capacity)) return 'atRisk';
    return bounds.length > 0 ? 'onTrack' : 'noWindows';
};

// The date is inclusive in the chosen local zone. Skip whole weeks arithmetically and clip today's first window.
const capacityUntil = (windows: readonly WeeklyWindow[], weekday: number, todayMinute: number, daysAfterToday: number): number => {
    const fullWeeks = Math.floor(daysAfterToday / daysPerWeek);
    const lastDays = daysAfterToday % daysPerWeek;
    return windows.reduce((total, window) => {
        const day = (window.weekday - weekday + daysPerWeek) % daysPerWeek;
        const today = day === 0 ? Math.max(0, window.startMinute + window.minutes - Math.max(window.startMinute, todayMinute)) : 0;
        return total + today + (fullWeeks + (day > 0 && day <= lastDays ? 1 : 0)) * window.minutes;
    }, 0);
};

export const targetFeasibility = (target: LevelingTargetOutlook, windows: readonly WeeklyWindow[], now: Date, zone: string) => {
    const parts = new Intl.DateTimeFormat('en-GB', { timeZone: zone, year: 'numeric', month: '2-digit', day: '2-digit',
        hourCycle: 'h23', hour: '2-digit', minute: '2-digit', second: '2-digit' }).formatToParts(now);
    const part = (key: Intl.DateTimeFormatPartTypes) => Number(parts.find(item => item.type === key)?.value);
    const today = Date.UTC(part('year'), part('month') - 1, part('day'));
    const todayMinute = part('hour') * 60 + part('minute') + part('second') / 60;
    const days = (Date.parse(`${target.target.date}T00:00:00Z`) - today) / 86400000;
    const minutesLeft = (days + 1) * dayMinutes - todayMinute;
    const played = range(target.pace.played.minimumSeconds, target.pace.played.maximumSeconds, target.rested.optimisticPlayedSecondsSaved);
    const calendar = range(target.pace.calendar.minimumSeconds, target.pace.calendar.maximumSeconds);
    const weekday = new Date(today).getUTCDay();
    const capacity = windows.length > 0 && minutesLeft > 0 ? capacityUntil(windows, weekday, todayMinute, days) : undefined;
    const weeks = minutesLeft / (dayMinutes * daysPerWeek);
    const status = statusOf(target, minutesLeft, played, calendar, capacity);
    return {
        status,
        pastDeadline: minutesLeft <= 0,
        hoursNeeded: status !== 'observedReached' && weeks > 0 && played && { fast: played.fast / 3600 / weeks, slow: played.slow / 3600 / weeks },
        hoursAvailable: capacity != null ? capacity / 60 / weeks : undefined,
    };
};
