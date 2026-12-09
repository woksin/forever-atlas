// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const minute = 60_000;
const minutesPerDay = 1440;
const wrapDay = (minutes: number): number => ((minutes % minutesPerDay) + minutesPerDay) % minutesPerDay;
const epochMinute = (instant: Date): number => Math.floor(instant.getTime() / minute);

/** A wall-clock minute has no date. Use the closest signed difference, not a claimed realm time zone. */
const signedDifference = (minutes: number): number => wrapDay(minutes + minutesPerDay / 2) - minutesPerDay / 2;

export const observedRealmOffset = (minuteOfDay: number, observedAt: Date, now: Date): number | undefined =>
    Number.isFinite(observedAt.getTime()) && observedAt <= now ? signedDifference(minuteOfDay - epochMinute(observedAt)) : undefined;

export const currentRealmMinute = (now: Date, offset: number): number => wrapDay(epochMinute(now) + offset);

export const offsetFromLocal = (now: Date, offset: number): number => signedDifference(offset + now.getTimezoneOffset());

/** A single wall time, with or without an English or Norwegian realm-time suffix. */
export const parseRealmTime = (text: string): number | undefined => {
    const time = /^(\d{1,2}):([0-5]\d)(?:\s+(?:server(?:tid)?|realm))?$/i.exec(text.trim());
    if (!time || Number(time[1]) >= 24) return undefined;
    return Number(time[1]) * 60 + Number(time[2]);
};

/** Next strictly future occurrence, assuming the reported realm offset has not changed. */
export const nextRealmTime = (requestedMinute: number, now: Date, offset: number): Date => {
    const wait = wrapDay(requestedMinute - currentRealmMinute(now, offset)) || minutesPerDay;
    return new Date((epochMinute(now) + wait) * minute);
};

/** The conversion window is at most 24 hours. Check offsets along it, including the last instant. */
export const localOffsetChanges = (start: Date, end: Date): boolean => {
    const initial = start.getTimezoneOffset();
    for (let at = start.getTime() + 60 * minute; at < end.getTime(); at += 60 * minute) {
        if (new Date(at).getTimezoneOffset() !== initial) return true;
    }
    return end.getTimezoneOffset() !== initial;
};
