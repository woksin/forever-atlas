// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../Localization/fillTemplate.ts';
import type { RecapText } from './recapText';

export interface RecapPeriod {
    label: string;
    start: string;
    end: string;
    timeZone: string;
}

const millisecondsPerDay = 86400000;
const dateLabel = (day: Date): string => day.toISOString().slice(0, 10);
const plusDays = (day: Date, count: number): Date => {
    const result = new Date(day);
    result.setUTCDate(result.getUTCDate() + count);
    return result;
};

/** UTC is used for calendar arithmetic only; membership is determined in the user's time zone. */
export const recapPeriod = (text: RecapText['period'], picked: string, today: string, timeZone: string): RecapPeriod | undefined => {
    if (!picked) {
        const start = dateLabel(plusDays(new Date(`${today}T00:00:00Z`), -6));
        return { label: text.last7Days, start, end: today, timeZone };
    }

    if (!/^\d{4}-\d{2}-\d{2}$/.test(picked) || picked < '0001-01-01' || picked > today) return undefined;
    const day = new Date(`${picked}T00:00:00Z`);
    if (!Number.isFinite(+day) || dateLabel(day) !== picked) return undefined;
    const monday = isoWeekStart(picked);
    const thursday = plusDays(new Date(`${monday}T00:00:00Z`), 3);
    const year = dateLabel(thursday).slice(0, 4);
    const yearStart = new Date(`${year}-01-01T00:00:00Z`);
    const week = Math.floor((+thursday - +yearStart) / (7 * millisecondsPerDay)) + 1;
    return { label: fillTemplate(text.isoWeek, { year, week: String(week).padStart(2, '0') }), start: monday, end: isoWeekEnd(monday), timeZone };
};

export const recapPreviousRange = ({ start, end }: Pick<RecapPeriod, 'start' | 'end'>) => {
    const first = new Date(`${start}T00:00:00Z`);
    const dates = (+new Date(`${end}T00:00:00Z`) - +first) / millisecondsPerDay + 1;
    const previousStart = dateLabel(plusDays(first, -dates));
    return previousStart < '0001-01-01' ? undefined : { start: previousStart, end: dateLabel(plusDays(first, -1)) };
};

export const isoWeekStart = (day: string): string => {
    const date = new Date(`${day}T00:00:00Z`);
    return dateLabel(plusDays(date, -((date.getUTCDay() + 6) % 7)));
};

export const isoWeekEnd = (monday: string): string => dateLabel(plusDays(new Date(`${monday}T00:00:00Z`), 6));

export const recapDayOf = (timeZone: string, now: Date) => {
    const format = new Intl.DateTimeFormat('en-US', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' });
    return (value: Date | string | null | undefined): string | undefined => {
        if (value == null) return undefined;
        const instant = new Date(value);
        if (!Number.isFinite(+instant) || +instant > +now) return undefined;
        const parts = format.formatToParts(instant);
        const part = (type: string) => parts.find(item => item.type === type)!.value;
        return `${part('year').padStart(4, '0')}-${part('month')}-${part('day')}`;
    };
};

type Instant = Date | string | null | undefined;
const instantAt = (value: Instant): number => value == null ? NaN : +new Date(value);

/** Visit windows are exact instants, not whole days. The lower bound is exclusive. */
export const containsVisitInstant = (from: Date, to: Date) => (value: Instant): boolean => {
    const at = instantAt(value);
    return at > +from && at <= +to;
};

export const containsInstant = (period: RecapPeriod, now: Date) => {
    const dayOf = recapDayOf(period.timeZone, now);
    return (value: Date | string | null | undefined): boolean => {
        const day = dayOf(value);
        return day != null && day >= period.start && day <= period.end;
    };
};

export const formatInZone = (locale: string | undefined, timeZone: string, timeFormat: 'system' | 'hour12' | 'hour24') => {
    const dateTime = new Intl.DateTimeFormat(locale, {
        dateStyle: 'medium', timeStyle: 'short', timeZone,
        hour12: timeFormat === 'system' ? undefined : timeFormat === 'hour12',
    });
    return (date: Date) => dateTime.format(new Date(date));
};
