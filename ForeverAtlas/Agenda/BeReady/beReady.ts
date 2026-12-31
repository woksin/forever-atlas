// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const maxSteps = 20;
export const maxStepMinutes = 600;
export const maxSpare = 240;

const minutesInDay = 24 * 60;

export interface Step {
    name: string;
    minutes: number;
}

export interface Steps {
    steps: readonly Step[];
    /** Numbers, from 1, of the written lines that are not a name, a comma and minutes. */
    unread: readonly number[];
    /** More lines than the page takes. */
    tooMany: boolean;
}

/** A time of day. Minutes are counted from midnight on the day of the start. */
export interface Moment {
    clock: string;
    dayBefore: boolean;
}

export interface Plan {
    logIn: Moment;
    steps: readonly (Step & { at: Moment })[];
    /** The spare time right before the start, when there is any. */
    spare?: { minutes: number; at: Moment };
    start: Moment;
}

/** HH:MM on a 24 hour clock, in minutes after midnight. */
export const parseClock = (text: string): number | undefined => {
    const match = /^([01]?\d|2[0-3]):([0-5]\d)$/.exec(text.trim());
    return match ? Number(match[1]) * 60 + Number(match[2]) : undefined;
};

/** Whole minutes within the limits. */
export const parseMinutes = (text: string, least: number, most: number): number | undefined => {
    const trimmed = text.trim();
    if (!/^\d{1,3}$/.test(trimmed)) return undefined;
    const minutes = Number(trimmed);
    return minutes >= least && minutes <= most ? minutes : undefined;
};

/** One step per line, as in `Repair and restock, 10`. A name may contain commas, so the last one separates. */
export const parseSteps = (text: string): Steps => {
    const written = text.split('\n').map((line, index) => ({ line: line.trim(), number: index + 1 })).filter(({ line }) => line);
    const steps: Step[] = [];
    const unread: number[] = [];
    for (const { line, number } of written) {
        const comma = line.lastIndexOf(',');
        const name = line.slice(0, Math.max(comma, 0)).trim();
        const minutes = parseMinutes(line.slice(comma + 1), 1, maxStepMinutes);
        if (!name || minutes === undefined) unread.push(number);
        else steps.push({ name, minutes });
    }
    return { steps, unread, tooMany: written.length > maxSteps };
};

const moment = (minutes: number): Moment => {
    const ofDay = (minutes + minutesInDay) % minutesInDay;
    const two = (value: number) => String(value).padStart(2, '0');
    return { clock: `${two(Math.floor(ofDay / 60))}:${two(ofDay % 60)}`, dayBefore: minutes < 0 };
};

/**
 * Counts back from the start: the steps in the order written, then the spare time, then the start.
 * Plain clock arithmetic, so a clock change in between is not seen. Undefined at 24 hours or more.
 */
export const planBackwards = (start: number, spare: number, steps: readonly Step[]): Plan | undefined => {
    const total = steps.reduce((sum, step) => sum + step.minutes, spare);
    if (total >= minutesInDay) return undefined;
    let next = start - total;
    const logIn = moment(next);
    const timed = steps.map(step => {
        const at = moment(next);
        next += step.minutes;
        return { ...step, at };
    });
    return { logIn, steps: timed, ...(spare > 0 ? { spare: { minutes: spare, at: moment(next) } } : {}), start: moment(start) };
};
