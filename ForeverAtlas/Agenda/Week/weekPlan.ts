// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * A block the player planned (ADR 0158). The day and start are a calendar date and a wall-clock minute in the
 * player's own local time. They are not an instant, so they are never converted between time zones.
 */
export interface PlannedBlock {
    id: string;
    characterId?: string;
    kind: string;
    title: string;
    day: string;
    startMinute: number;
    minutes: number;
    source: string;
    sourceId?: string;
}

/** The quiet-hours part of the notification delivery policy: local minutes and a weekday mask with Sunday in bit 0. */
export interface QuietHours {
    quietEnabled: boolean;
    startMinute: number;
    endMinute: number;
    daysMask: number;
}

export const blockKinds = ['farm', 'craft', 'other'] as const;
export const minimumBlockMinutes = 5;
export const maximumBlockMinutes = 720;
export const maximumBlockTitle = 120;

const minutesPerDay = 1440;
const preferredStart = 19 * 60;

const weekdayOf = (day: string, offset: number): number => {
    const [year, month, date] = day.split('-').map(Number);
    return new Date(Date.UTC(year, month - 1, date + offset)).getUTCDay();
};

/**
 * Whether a block touches the quiet hours. Plain wall-clock arithmetic: a quiet window belongs to the weekday it
 * starts on, as it does for notifications, and a daylight saving change inside the block is not modelled.
 */
export const overlapsQuietHours = (quiet: QuietHours | undefined, day: string, startMinute: number, minutes: number): boolean => {
    if (!quiet?.quietEnabled) return false;
    const overnight = quiet.endMinute < quiet.startMinute;
    return [-1, 0, 1].some(offset => {
        if (!(quiet.daysMask & (1 << weekdayOf(day, offset)))) return false;
        const from = offset * minutesPerDay + quiet.startMinute;
        const to = offset * minutesPerDay + quiet.endMinute + (overnight ? minutesPerDay : 0);
        return startMinute < to && from < startMinute + minutes;
    });
};

export interface PlacementSuggestion {
    day: string;
    startMinute: number;
    /** No half-hour start on that day was free of both quiet hours and other planned blocks. */
    noFreeStart: boolean;
}

/**
 * A starting point for where a block could go, for the player to change. Deterministic and explainable: the day of
 * the shown week, today or later, with the least planned time; then the half-hour start nearest 19:00 that does
 * not touch quiet hours or another planned block. It knows nothing about the game and promises nothing.
 */
export const suggestPlacement = (dates: string[], today: string, blocks: PlannedBlock[], minutes: number, quiet?: QuietHours): PlacementSuggestion => {
    const upcoming = dates.filter(date => date >= today);
    const pool = upcoming.length > 0 ? upcoming : dates;
    const plannedOn = (date: string) => blocks.filter(block => block.day === date).reduce((sum, block) => sum + block.minutes, 0);
    const day = pool.reduce((best, date) => plannedOn(date) < plannedOn(best) ? date : best, pool[0]);
    // Minutes of the chosen day that are taken, including the part of the previous day's blocks that runs past midnight.
    const previous = new Date(Date.UTC(Number(day.slice(0, 4)), Number(day.slice(5, 7)) - 1, Number(day.slice(8, 10)) - 1)).toISOString().slice(0, 10);
    const taken = [
        ...blocks.filter(block => block.day === day).map(block => ({ from: block.startMinute, to: block.startMinute + block.minutes })),
        ...blocks.filter(block => block.day === previous && block.startMinute + block.minutes > minutesPerDay)
            .map(block => ({ from: 0, to: block.startMinute + block.minutes - minutesPerDay })),
    ];
    const free = Array.from({ length: 48 }, (_, index) => index * 30)
        .filter(start => start + minutes <= minutesPerDay
            && !overlapsQuietHours(quiet, day, start, minutes)
            && !taken.some(span => start < span.to && span.from < start + minutes))
        .sort((left, right) => Math.abs(left - preferredStart) - Math.abs(right - preferredStart) || left - right);
    return { day, startMinute: free[0] ?? preferredStart, noFreeStart: free.length === 0 };
};

export const minuteToInput = (minute: number): string =>
    `${String(Math.floor(minute / 60)).padStart(2, '0')}:${String(minute % 60).padStart(2, '0')}`;

export const inputToMinute = (value: string): number | undefined => {
    const match = /^(\d{2}):(\d{2})$/.exec(value);
    if (!match) return undefined;
    const minute = Number(match[1]) * 60 + Number(match[2]);
    return Number(match[1]) < 24 && Number(match[2]) < 60 ? minute : undefined;
};

export const isDay = (value: string): boolean =>
    /^\d{4}-\d{2}-\d{2}$/.test(value) && !Number.isNaN(new Date(`${value}T00:00:00Z`).getTime());

/** A wall-clock minute of a day as the locale writes clock times. The end of a block may run past midnight. */
export const clockTime = (minute: number, locale: string): string =>
    new Intl.DateTimeFormat(locale, { hour: 'numeric', minute: '2-digit', timeZone: 'UTC' }).format(new Date(Date.UTC(2000, 0, 1, 0, minute)));

/** A floating iCalendar local date-time: no zone, so a calendar shows it at that clock time wherever it is opened. */
export const floatingDateTime = (day: string, minute: number): string => {
    const [year, month, date] = day.split('-').map(Number);
    return new Date(Date.UTC(year, month - 1, date, 0, minute)).toISOString().slice(0, 19).replace(/[-:]/g, '');
};
