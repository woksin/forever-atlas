// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Presentation only: copper as gold/silver/copper with a sign. Sums and rates are computed server-side. */
export const formatSignedCopper = (copper: number, alwaysSign = false, locale: string | undefined): string => {
    const magnitude = Math.abs(Math.trunc(copper));
    const gold = Math.floor(magnitude / 10000);
    const silver = Math.floor((magnitude % 10000) / 100);
    const rest = magnitude % 100;
    const sign = copper < 0 ? '−' : alwaysSign && copper > 0 ? '+' : '';
    return `${sign}${gold.toLocaleString(locale ?? 'en-US')}g ${silver}s ${rest}c`;
};

/** An amount that may be unknown. Unknown is never shown as zero. */
export const formatOptionalCopper = (copper: number | undefined | null, unknown = 'Unknown', locale: string | undefined): string =>
    copper === undefined || copper === null ? unknown : formatSignedCopper(copper, false, locale);

export const formatRate = (copperPerHour: number | undefined | null, unknown = 'Unknown', locale: string | undefined): string =>
    copperPerHour === undefined || copperPerHour === null ? unknown : `${formatSignedCopper(copperPerHour, false, locale)}/h`;

/**
 * Reads a gold amount typed as "12", "12.5" or "12.3456" into whole copper, using integer arithmetic.
 * Returns undefined when the text is not a non-negative amount with at most four decimals.
 */
export const parseGoldToCopper = (text: string): number | undefined => {
    const match = /^(\d{1,9})(?:\.(\d{1,4}))?$/.exec(text.trim());
    if (!match) return undefined;
    return Number(match[1]) * 10000 + Number((match[2] ?? '').padEnd(4, '0'));
};

export const formatDuration = (seconds: number | undefined | null, unknown = 'Unknown'): string => {
    if (seconds === undefined || seconds === null) return unknown;
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    return hours > 0 ? `${hours}h ${minutes}m` : `${minutes}m`;
};

/** Local date and time of an instant stored in UTC. */
export const formatInstant = (value: Date | string | undefined | null, unknown = 'Unknown', locale: string | undefined): string =>
    value ? new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value)) : unknown;

/** Value of a datetime-local input for an instant, in the browser's time zone. */
export const toLocalInput = (value: Date): string => {
    const pad = (part: number) => String(part).padStart(2, '0');
    return `${value.getFullYear()}-${pad(value.getMonth() + 1)}-${pad(value.getDate())}T${pad(value.getHours())}:${pad(value.getMinutes())}`;
};

/** Instant for a datetime-local input value; undefined when empty or not a date. */
export const fromLocalInput = (text: string): Date | undefined => {
    if (!text) return undefined;
    const value = new Date(text);
    return Number.isNaN(value.getTime()) ? undefined : value;
};
