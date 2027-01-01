// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { parseClock, parseMinutes } from '../BeReady/beReady.ts';
import type { OneMoreRunPlan } from './OneMoreRunPlan';
import type { OneMoreRunResult } from './OneMoreRunResult';
import { OneMoreRunVerdict } from './OneMoreRunVerdict.ts';

const minutesInDay = 24 * 60;
const maxRuns = 30;
const maxBreak = 600;

const readRuns = (text: string) => {
    // Spaces can join units within a duration, but a line break, comma or semicolon always separates runs.
    const entries = text.matchAll(/(?:(?<hours>\d+)h(?:[^\S\r\n]*(?<extra>\d+)[^\S\r\n]*m(?:in)?)?|(?<clockHours>\d+):(?<clockMinutes>[0-5]\d)|(?<minutes>\d+)(?:[^\S\r\n]*m(?:in)?)?)(?=[\s,;]|$)|[^\s,;]+/gi);
    const lengths: number[] = [];
    for (const { 0: entry, groups } of entries) {
        const { hours, extra, clockHours, clockMinutes, minutes } = groups ?? {};
        const length = Number(hours ?? clockHours ?? 0) * 60 + Number(extra ?? clockMinutes ?? minutes ?? 0);
        if (!(length >= 1 && length < minutesInDay)) return { kind: 'unreadable', entry } as const;
        if (lengths.length <= maxRuns) lengths.push(length);
    }
    if (lengths.length > maxRuns) return { kind: 'tooMany' } as const;
    return lengths.length ? { kind: 'ready', lengths } as const : { kind: 'missing' } as const;
};

const planRuns = (lengths: readonly number[], now: number, stop: number, pause: number): OneMoreRunPlan => {
    const untilStop = (stop - now + minutesInDay) % minutesInDay;
    const available = untilStop - pause;
    const total = lengths.length;
    const fit = lengths.filter(length => length <= available).length;
    const verdict = fit === total ? OneMoreRunVerdict.Yes : fit === 0 ? OneMoreRunVerdict.No : OneMoreRunVerdict.Maybe;
    const sorted = [...lengths].sort((a, b) => a - b);
    const typical = Math.ceil((sorted[Math.floor((total - 1) / 2)] + sorted[Math.floor(total / 2)]) / 2);
    const latestStart = (length: number) => length <= untilStop ? now + untilStop - length : undefined;
    return {
        verdict, fit, total, untilStop,
        typicalEnd: now + pause + typical,
        latestTypicalStart: latestStart(typical),
        latestLongestStart: latestStart(sorted[total - 1]),
        typicalRuns: Math.floor(untilStop / (pause + typical)),
    };
};

/** No plan until every input is readable. Now is the local minute of the day. */
export const planOneMoreRun = (runText: string, stopText: string, breakText: string, now: number): OneMoreRunResult => {
    const runs = readRuns(runText);
    const stop = parseClock(stopText);
    const pause = parseMinutes(breakText.trim() || '0', 0, maxBreak);
    if (runs.kind !== 'ready' || stop === undefined || pause === undefined) {
        return {
            state: 'incomplete',
            runs: runs.kind === 'ready' ? undefined : runs,
            stop: stop !== undefined ? undefined : stopText.trim() ? 'invalid' : 'missing',
            breakInvalid: pause === undefined,
        };
    }
    return { state: 'ready', plan: planRuns(runs.lengths, now, stop, pause) };
};

/** Use UTC to format a clock offset without applying a zone or a daylight-saving change. */
export const formatRunClock = (minute: number, locale?: string): string =>
    new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23', timeZone: 'UTC' }).format(minute * 60_000);
