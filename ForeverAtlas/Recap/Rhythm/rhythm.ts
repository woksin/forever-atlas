// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterPlayReceipt } from '../../Agenda/PlaySessions/Listing';

type Receipt = Pick<CharacterPlayReceipt['receipt'], 'startedAt' | 'endedAt' | 'coinCopper' | 'xpDelta' | 'deaths'>;

type Day = { date: Date; minutes: number; coinCopper?: bigint; xpDelta?: bigint; deaths?: bigint };
type Hour = { day: number; hour: number; minutes: number; rates: number[] };

const minute = 60_000;
const hour = 60 * minute;
const yearDays = 365;
const minimumSamples = 3;

export const weekdayIndex = (date: Date) => (date.getDay() + 6) % 7;

const dateOn = (date: Date, offset = 0) => new Date(date.getFullYear(), date.getMonth(), date.getDate() + offset);

// Split on the local hour, or on a clock change that happens before that boundary.
const nextHour = (at: Date) => {
    const from = +at;
    const next = from + hour - at.getMinutes() * minute - at.getSeconds() * 1000 - at.getMilliseconds();
    const offset = at.getTimezoneOffset();
    if (new Date(next).getTimezoneOffset() === offset) return next;
    let low = from;
    let high = next;
    while (high - low > 1) {
        const middle = Math.floor((low + high) / 2);
        if (new Date(middle).getTimezoneOffset() === offset) low = middle;
        else high = middle;
    }
    return high;
};

const sumObserved = (total: bigint | undefined, value: number | null | undefined) =>
    value == null ? total : (total ?? 0n) + BigInt(value);

const median = (samples: number[]) => {
    if (samples.length < minimumSamples) return undefined;
    samples.sort((a, b) => a - b);
    const middle = Math.floor(samples.length / 2);
    return samples.length % 2 ? samples[middle] : (samples[middle - 1] + samples[middle]) / 2;
};

// Receipt outcomes are only known at whole-session granularity, not minute by minute.
const recordOutcome = (day: Day | undefined, receipt: Receipt) => {
    if (!day) return;
    day.coinCopper = sumObserved(day.coinCopper, receipt.coinCopper);
    day.xpDelta = sumObserved(day.xpDelta, receipt.xpDelta);
    day.deaths = sumObserved(day.deaths, receipt.deaths);
};

const recordMinutes = (days: Map<number, Day>, buckets: Hour[], from: number, to: number) => {
    const touched = new Set<Hour>();
    for (let cursor = from; cursor < to;) {
        const at = new Date(cursor);
        const next = Math.min(to, nextHour(at));
        const minutes = (next - cursor) / minute;
        const day = days.get(+dateOn(at));
        if (day) day.minutes += minutes;
        const bucket = buckets[weekdayIndex(at) * 24 + at.getHours()];
        bucket.minutes += minutes;
        touched.add(bucket);
        cursor = next;
    }
    return touched;
};

// Rates are whole-session values. Count each receipt at most once per hour-of-week bucket.
const recordRate = (buckets: Set<Hour>, coinCopper: Receipt['coinCopper'], duration: number) => {
    if (coinCopper == null || duration <= 0) return;
    const rate = coinCopper * hour / duration;
    for (const bucket of buckets) bucket.rates.push(rate);
};

const summarizeHour = ({ day, hour, minutes, rates }: Hour) => ({ day, hour, minutes, medianCopperPerHour: median(rates) });

const bestHour = (hours: ReturnType<typeof summarizeHour>[]) => {
    // Calendar order breaks ties: Monday first, then earlier hours within the day.
    let best: (typeof hours)[number] | undefined;
    let highest = -Infinity;
    for (const bucket of hours) {
        const rate = bucket.medianCopperPerHour;
        if (rate === undefined || rate <= highest) continue;
        best = bucket;
        highest = rate;
    }
    return best;
};

const withinWindow = (from: number, to: number, start: number, end: number) =>
    Number.isFinite(from) && to >= Math.max(from, start) && to <= end;

export const aggregateRhythm = (receipts: readonly Receipt[], now: Date) => {
    const days = Array.from({ length: yearDays }, (_, index): Day => ({ date: dateOn(now, index + 1 - yearDays), minutes: 0 }));
    const daysByDate = new Map(days.map(day => [+day.date, day]));
    const start = +days[0].date;
    const buckets = Array.from({ length: 7 * 24 }, (_, index): Hour => ({ day: Math.floor(index / 24), hour: index % 24, minutes: 0, rates: [] }));
    let count = 0;
    let since: number | undefined;

    for (const receipt of receipts) {
        const from = +new Date(receipt.startedAt);
        const to = +new Date(receipt.endedAt);
        if (!withinWindow(from, to, start, +now)) continue;
        const visibleStart = Math.max(from, start);
        count++;
        since = Math.min(since ?? visibleStart, visibleStart);
        recordOutcome(daysByDate.get(+dateOn(new Date(to))), receipt);
        recordRate(recordMinutes(daysByDate, buckets, visibleStart, to), receipt.coinCopper, to - from);
    }

    const hours = buckets.map(summarizeHour);
    return { days, hours, count, since, bestEvening: bestHour(hours) };
};
