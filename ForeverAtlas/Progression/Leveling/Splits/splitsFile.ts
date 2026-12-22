// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { LevelTimelineEntry } from '../PlayedTime';
import type { SharedSplit } from './SharedSplit';
import type { SplitDocument } from './SplitDocument';

export const maxSplitsFileBytes = 16 * 1024;
export const maxNicknameLength = 24;
export const defaultNickname = 'Runner';
const maxLevel = 1000;
// More than a year of played time on one level is outside the v1 file format.
const maxSplitSeconds = 365 * 24 * 60 * 60;
const rulesets = ['PvE', 'PvP', 'RP', 'RP-PvP', 'Hardcore'];
const classes = ['DEATHKNIGHT', 'DEMONHUNTER', 'DRUID', 'EVOKER', 'HUNTER', 'MAGE', 'MONK', 'PALADIN', 'PRIEST', 'ROGUE', 'SHAMAN', 'WARLOCK', 'WARRIOR'];
const requiredFields = ['version', 'nickname', 'levels'];
const optionalFields = ['ruleset', 'class'];
const splitFields = ['level', 'seconds', 'estimated'];
const forbiddenInNickname = /[\p{Cc}\p{Cf}\p{Cs}\p{Zl}\p{Zp}]/u;

const isRecord = (value: unknown): value is Record<string, unknown> =>
    value !== null && typeof value === 'object' && Object.getPrototypeOf(value) === Object.prototype;
const hasField = (value: Record<string, unknown>, field: string) => Object.prototype.hasOwnProperty.call(value, field);
const hasExactFields = (value: Record<string, unknown>, required: readonly string[], optional: readonly string[] = []) =>
    required.every(field => hasField(value, field)) && Object.keys(value).every(field => required.includes(field) || optional.includes(field));
const integerBetween = (value: unknown, min: number, max: number): value is number =>
    typeof value === 'number' && Number.isSafeInteger(value) && value >= min && value <= max;
const knownValue = (value: unknown, choices: readonly string[]): value is string => typeof value === 'string' && choices.includes(value);
const validNickname = (value: unknown): value is string => typeof value === 'string' && value.length <= maxNicknameLength * 2 &&
    value.trim().length > 0 && !forbiddenInNickname.test(value) && Array.from(value).length <= maxNicknameLength;

export const knownRuleset = (value: unknown) => knownValue(value, rulesets) ? value : undefined;

export const classToken = (value: string | undefined) => {
    const token = value?.trim().toUpperCase().replace(/[ _-]/g, '');
    return knownValue(token, classes) ? token : undefined;
};

const readLevel = (value: unknown): SharedSplit | undefined => {
    if (!isRecord(value) || !hasExactFields(value, splitFields)) return undefined;
    const { level, seconds, estimated } = value;
    if (!integerBetween(level, 1, maxLevel)) return undefined;
    if (!integerBetween(seconds, 0, maxSplitSeconds) || typeof estimated !== 'boolean') return undefined;
    return { level, seconds, estimated };
};

const readLevels = (value: unknown): SharedSplit[] | undefined => {
    if (!Array.isArray(value) || !integerBetween(value.length, 1, maxLevel)) return undefined;
    const levels = new Map<number, SharedSplit>();
    for (const raw of value) {
        const split = readLevel(raw);
        if (!split || levels.has(split.level)) return undefined;
        levels.set(split.level, split);
    }
    return Array.from(levels.values());
};

const validMetadata = (value: Record<string, unknown>) =>
    (!hasField(value, 'ruleset') || knownValue(value.ruleset, rulesets)) &&
    (!hasField(value, 'class') || knownValue(value.class, classes));

/** Applies the same exact allowlist to files and to data read back from browser storage. */
export const validateSplits = (value: unknown): SplitDocument | undefined => {
    if (!isRecord(value) || !hasExactFields(value, requiredFields, optionalFields)) return undefined;
    const { version, nickname, ruleset, class: characterClass } = value;
    if (version !== 1 || !validNickname(nickname) || !validMetadata(value)) return undefined;
    const levels = readLevels(value.levels);
    if (!levels) return undefined;

    const document: SplitDocument = { version, nickname, levels };
    if (knownValue(ruleset, rulesets)) document.ruleset = ruleset;
    if (knownValue(characterClass, classes)) document.class = characterClass;
    return document;
};

export const buildSplitsDocument = (
    source: { timeline: readonly LevelTimelineEntry[]; ruleset?: string; class?: string },
    nickname = defaultNickname,
    includeClass = false,
) => {
    const document: SplitDocument = {
        version: 1,
        nickname: Array.from(nickname.trim()).slice(0, maxNicknameLength).join('').trim() || defaultNickname,
        levels: [],
    };
    const ruleset = knownRuleset(source.ruleset);
    if (ruleset) document.ruleset = ruleset;
    const token = includeClass ? classToken(source.class) : undefined;
    if (token) document.class = token;
    for (const { level, playedSeconds, isCurrent, isEstimate } of source.timeline) {
        if (!isCurrent && playedSeconds != null) document.levels.push({ level, seconds: playedSeconds, estimated: isEstimate });
    }
    return validateSplits(document);
};

export const fitsSplitsText = (text: string, limit = maxSplitsFileBytes) =>
    text.length <= limit && new TextEncoder().encode(text).byteLength <= limit;

const tooLarge = { kind: 'tooLarge' } as const;
const invalidFile = { kind: 'invalidFile' } as const;

export const parseSplitsText = (text: string) => {
    if (!fitsSplitsText(text)) return tooLarge;
    try {
        const parsed: unknown = JSON.parse(text);
        const splits = validateSplits(parsed);
        return splits ? { kind: 'accepted' as const, splits } : invalidFile;
    } catch {
        return invalidFile;
    }
};

export const readSplitsFile = async (file: Pick<Blob, 'size' | 'arrayBuffer'>) => {
    if (file.size > maxSplitsFileBytes) return tooLarge;
    let bytes: ArrayBuffer;
    try {
        bytes = await file.arrayBuffer();
    } catch {
        return { kind: 'readFailed' } as const;
    }
    if (bytes.byteLength > maxSplitsFileBytes) return tooLarge;
    try {
        return parseSplitsText(new TextDecoder('utf-8', { fatal: true }).decode(bytes));
    } catch {
        return invalidFile;
    }
};
