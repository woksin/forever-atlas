// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { listCode, normalizeEntry, repeatableShuffle } from '../repeatableShuffle.ts';

export const maxNames = 100;

export interface DrawNames {
    /** Each name once, as first written and in the order it was written. */
    names: string[];
    /** Names written more than once. They count once, so two people with one name need different ones. */
    repeated: string[];
    /** How many different names came after the first {@link maxNames}. */
    overLimit: number;
}

const entryKey = (value: string) => normalizeEntry(value.replace(/\s+/g, ' '));

const sortedKeys = (names: readonly string[]) => names.map(entryKey).sort();

/** Reads one name per line. Commas and semicolons also separate, since a list is often pasted from a chat. */
export const parseNames = (value: string): DrawNames => {
    const byKey = new Map<string, string>();
    const repeated = new Map<string, string>();
    for (const part of value.split(/[\r\n,;]+/)) {
        const key = entryKey(part);
        if (!key) continue;
        const first = byKey.get(key);
        if (first === undefined) byKey.set(key, part.trim().replace(/\s+/g, ' '));
        else repeated.set(key, first);
    }
    const names = [...byKey.values()];
    return { names: names.slice(0, maxNames), repeated: [...repeated.values()], overLimit: Math.max(0, names.length - maxNames) };
};

/** Adds the names that are not already written, each on its own line. */
export const addNames = (value: string, names: readonly string[]): string => {
    const present = new Set(value.split(/[\r\n,;]+/).map(entryKey));
    const missing = names.filter(name => !present.has(entryKey(name)));
    return [...(value.trim() ? [value.trimEnd()] : []), ...missing].join('\n');
};

/** The same for everyone with the same names. The word is not part of it, so it can be compared before the word is said. */
export const namesCode = (names: readonly string[]) => listCode(sortedKeys(names));

export const isWord = (word: string) => !!entryKey(word);

/** The drawn order. Capitals, spacing and the order the names were written in do not matter. */
export const drawOrder = (names: readonly string[], word: string): string[] => {
    const keys = sortedKeys(names);
    const byKey = new Map(names.map(name => [entryKey(name), name]));
    return repeatableShuffle(JSON.stringify(['draw', entryKey(word), keys]), keys).map(key => byKey.get(key)!);
};
