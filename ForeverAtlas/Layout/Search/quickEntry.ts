// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { searchInput } from './searchInput.ts';

/**
 * Keyword lists as written in the translations: alternatives are comma separated, and each weekday lists its aliases
 * with `|`, starting on Sunday to match `Date.getDay()`.
 */
export interface QuickEntryKeywords {
    remind: string;
    goal: string;
    farm: string;
    by: string;
    today: string;
    tomorrow: string;
    weekdays: string;
}

/** What a quick entry line asks for. It only prefills the matching palette action form; it never saves anything. */
export type QuickEntry =
    | { kind: 'ledgerEntry'; direction: 'income' | 'expense'; copper: number; description: string }
    | { kind: 'reminder'; text: string; dueText: string }
    | { kind: 'goldGoal'; name: string; copper: number; deadline: string }
    | { kind: 'farmSession'; startText: string; endText: string; copper: number; note: string };

const copperPerUnit: Record<string, number> = { g: 10000, s: 100, c: 1, k: 10000000 };
const maximumDigits = 9;

const list = (text: string, separator = ',') => text.split(separator).map(word => word.trim().toLowerCase()).filter(Boolean);

/** Gold written as a form field value: whole copper as `12` or `12.5` gold, the shape the forms already parse. */
export const copperToGoldText = (copper: number): string => {
    const gold = Math.floor(copper / 10000);
    const rest = copper % 10000;
    return rest === 0 ? String(gold) : `${gold}.${String(rest).padStart(4, '0').replace(/0+$/, '')}`;
};

/** `1g20s`, `1.5k` and `250g` as whole copper; undefined for anything else, a fraction of a copper or zero. */
export const parseCopper = (text: string): number | undefined => {
    const token = text.trim().toLowerCase();
    if (!/^(?:\d+(?:[.,]\d+)?[gskc])+$/.test(token)) return undefined;
    const seen = new Set<string>();
    let total = 0;
    for (const [, whole, fraction = '', unit] of token.matchAll(/(\d+)(?:[.,](\d+))?([gskc])/g)) {
        if (seen.has(unit) || whole.length > maximumDigits || fraction.length > maximumDigits) return undefined;
        seen.add(unit);
        const scale = 10 ** fraction.length;
        const fractional = Number(fraction) * copperPerUnit[unit];
        if (fractional % scale !== 0) return undefined;
        total += Number(whole) * copperPerUnit[unit] + fractional / scale;
    }
    return total > 0 && Number.isSafeInteger(total) ? total : undefined;
};

const pad = (part: number) => String(part).padStart(2, '0');
const dateText = (date: Date) => `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
const dateTimeText = (date: Date) => `${dateText(date)}T${pad(date.getHours())}:${pad(date.getMinutes())}`;

const readIsoDate = (token: string): Date | undefined => {
    const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(token);
    if (!match) return undefined;
    const [year, month, day] = match.slice(1).map(Number);
    const date = new Date(year, month - 1, day);
    return date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day ? date : undefined;
};

/** Looks like a date but is not an unambiguous ISO date, for example `03/04` or `3.4.2026`. */
const looksLikeAmbiguousDate = (token: string) => /^\d{1,4}[/.-]\d{1,4}(?:[/.-]\d{1,4})?$/.test(token) && !readIsoDate(token);

const readTime = (token: string) => {
    const match = /^(\d{1,2}):(\d{2})$/.exec(token);
    return match && Number(match[1]) < 24 && Number(match[2]) < 60 ? { hours: Number(match[1]), minutes: Number(match[2]) } : undefined;
};

const addDays = (date: Date, days: number) => new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);
const startOfDay = (date: Date) => addDays(date, 0);

interface Vocabulary {
    remind: string[];
    goal: string[];
    farm: string[];
    by: string[];
    today: string[];
    tomorrow: string[];
    weekdays: string[][];
}

const vocabularyOf = (keywords: QuickEntryKeywords): Vocabulary => ({
    remind: list(keywords.remind), goal: list(keywords.goal), farm: list(keywords.farm), by: list(keywords.by),
    today: list(keywords.today), tomorrow: list(keywords.tomorrow), weekdays: list(keywords.weekdays).map(day => list(day, '|')),
});

interface DueParts { date?: Date; time?: { hours: number; minutes: number } }

/** A day word, date or time; null when the token is none of these, undefined when it is a date that cannot be read safely. */
const readDuePart = (token: string, vocabulary: Vocabulary, now: Date): DueParts | null | undefined => {
    const word = token.toLowerCase();
    if (vocabulary.today.includes(word)) return { date: startOfDay(now) };
    if (vocabulary.tomorrow.includes(word)) return { date: addDays(now, 1) };
    const weekday = vocabulary.weekdays.findIndex(aliases => aliases.includes(word));
    if (weekday >= 0) return { date: addDays(now, (weekday - now.getDay() + 7) % 7 || 7) };
    if (readTime(token)) return { time: readTime(token) };
    if (looksLikeAmbiguousDate(token)) return undefined;
    if (/^\d{4}-\d{2}-\d{2}$/.test(token)) {
        const date = readIsoDate(token);
        return date ? { date } : undefined;
    }
    return null;
};

/** The due moment of the day/time tokens as local `datetime-local` text; undefined when ambiguous or contradictory. */
const resolveDue = (tokens: string[], vocabulary: Vocabulary, now: Date): string | undefined => {
    let date: Date | undefined;
    let time: DueParts['time'];
    for (const token of tokens) {
        const part = readDuePart(token, vocabulary, now);
        if (!part || (part.date && date) || (part.time && time)) return undefined;
        date = part.date ?? date;
        time = part.time ?? time;
    }
    if (!date && !time) return '';
    const at = (day: Date) => new Date(day.getFullYear(), day.getMonth(), day.getDate(), time?.hours ?? 9, time?.minutes ?? 0);
    if (date) return dateTimeText(at(date));
    const today = at(startOfDay(now));
    return dateTimeText(today > now ? today : at(addDays(now, 1)));
};

const readReminder = (rest: string, vocabulary: Vocabulary, now: Date): QuickEntry | undefined => {
    const quoted = /^"([^"]+)"\s*(.*)$/.exec(rest);
    let text: string;
    let dueTokens: string[];
    if (quoted) {
        text = quoted[1].trim();
        dueTokens = quoted[2].split(/\s+/).filter(Boolean);
    } else {
        const words = rest.split(/\s+/).filter(Boolean);
        const firstDue = words.findIndex(word => readDuePart(word, vocabulary, now) !== null);
        const split = firstDue < 0 ? words.length : firstDue;
        text = words.slice(0, split).join(' ');
        dueTokens = words.slice(split);
    }
    const dueText = resolveDue(dueTokens, vocabulary, now);
    return text && dueText !== undefined ? { kind: 'reminder', text, dueText } : undefined;
};

const readGoal = (rest: string, vocabulary: Vocabulary): QuickEntry | undefined => {
    const words = rest.split(/\s+/).filter(Boolean);
    const byAt = words.findIndex(word => vocabulary.by.includes(word.toLowerCase()));
    const head = byAt < 0 ? words : words.slice(0, byAt);
    const tail = byAt < 0 ? [] : words.slice(byAt + 1);
    if (byAt >= 0 && (tail.length !== 1 || !readIsoDate(tail[0]))) return undefined;
    const amounts = head.filter(word => parseCopper(word) !== undefined);
    if (amounts.length !== 1) return undefined;
    const name = head.filter(word => word !== amounts[0]).join(' ');
    return { kind: 'goldGoal', name, copper: parseCopper(amounts[0])!, deadline: tail[0] ?? '' };
};

const readDurationMinutes = (token: string) => {
    const match = /^(?:(\d{1,3})h)?(?:(\d{1,4})m)?$/i.exec(token);
    const minutes = match ? Number(match[1] ?? 0) * 60 + Number(match[2] ?? 0) : 0;
    return minutes > 0 ? minutes : undefined;
};

const readFarm = (rest: string, now: Date): QuickEntry | undefined => {
    const [first, ...others] = rest.split(/\s+/).filter(Boolean);
    const minutes = first ? readDurationMinutes(first) : undefined;
    if (!minutes) return undefined;
    const copper = others[0] ? parseCopper(others[0]) : undefined;
    const note = others.slice(copper === undefined ? 0 : 1).join(' ');
    const end = new Date(now.getFullYear(), now.getMonth(), now.getDate(), now.getHours(), now.getMinutes());
    const start = new Date(end.getTime() - minutes * 60000);
    return { kind: 'farmSession', startText: dateTimeText(start), endText: dateTimeText(end), copper: copper ?? 0, note };
};

const readLedger = (text: string): QuickEntry | undefined => {
    const match = /^([+-])\s*(\S+)(?:\s+(.*))?$/.exec(text);
    const copper = match ? parseCopper(match[2]) : undefined;
    return match && copper !== undefined
        ? { kind: 'ledgerEntry', direction: match[1] === '+' ? 'income' : 'expense', copper, description: (match[3] ?? '').trim() }
        : undefined;
};

/**
 * Reads one palette line as a quick entry. It starts only on a leading `+`/`-` or a known verb followed by a space,
 * so `scope:` prefixes and ordinary search words are left alone. Anything unreadable or ambiguous yields undefined.
 */
export const parseQuickEntry = (input: string, now: Date, keywords: QuickEntryKeywords[]): QuickEntry | undefined => {
    const text = input.trim();
    if (!text || searchInput(text).scope) return undefined;
    if (text.startsWith('+') || text.startsWith('-')) return readLedger(text);
    const space = text.search(/\s/);
    if (space < 1) return undefined;
    const verb = text.slice(0, space).toLowerCase();
    const rest = text.slice(space).trim();
    const vocabularies = keywords.map(vocabularyOf);
    const matching = vocabularies.find(vocabulary => [...vocabulary.remind, ...vocabulary.goal, ...vocabulary.farm].includes(verb));
    if (!matching || !rest) return undefined;
    if (matching.remind.includes(verb)) return readReminder(rest, mergeVocabulary(vocabularies), now);
    if (matching.goal.includes(verb)) return readGoal(rest, mergeVocabulary(vocabularies));
    return readFarm(rest, now);
};

const mergeVocabulary = (vocabularies: Vocabulary[]): Vocabulary => ({
    remind: vocabularies.flatMap(v => v.remind), goal: vocabularies.flatMap(v => v.goal), farm: vocabularies.flatMap(v => v.farm),
    by: vocabularies.flatMap(v => v.by), today: vocabularies.flatMap(v => v.today), tomorrow: vocabularies.flatMap(v => v.tomorrow),
    weekdays: Array.from({ length: 7 }, (_, day) => vocabularies.flatMap(v => v.weekdays[day] ?? [])),
});
