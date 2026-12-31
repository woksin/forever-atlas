// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const normalizeEntry = (value: string) => value.trim().toLowerCase().normalize('NFC');

// FNV-1a.
const hash = (value: string) => {
    let result = 0x811C9DC5;
    for (let index = 0; index < value.length; index++) result = Math.imul(result ^ value.charCodeAt(index), 0x01000193) >>> 0;
    return result;
};

// Mulberry32: small, repeatable and good enough to shuffle a short list.
export const seededRandom = (seed: number) => {
    let state = seed >>> 0;
    return () => {
        state = (state + 0x6D2B79F5) >>> 0;
        let value = Math.imul(state ^ (state >>> 15), state | 1);
        value ^= value + Math.imul(value ^ (value >>> 7), value | 61);
        return ((value ^ (value >>> 14)) >>> 0) / 4294967296;
    };
};

/** The same key and entries always give the same order, on every machine. Changing this changes everyone's cards and draws. */
export const repeatableShuffle = (key: string, entries: readonly string[]): string[] => {
    const random = seededRandom(hash(key));
    const shuffled = [...entries];
    for (let index = shuffled.length - 1; index > 0; index--) {
        const other = Math.floor(random() * (index + 1));
        [shuffled[index], shuffled[other]] = [shuffled[other], shuffled[index]];
    }
    return shuffled;
};

/** Without 0, 1, I and O, which are easy to mix up when read aloud. */
const codeLetters = '23456789ABCDEFGHJKLMNPQRSTUVWXYZ';

/** Four characters that let two people check that they have the same list. */
export const listCode = (entries: readonly string[]) => {
    const value = hash(JSON.stringify(entries));
    return Array.from({ length: 4 }, (_, index) => codeLetters[(value >>> (index * 5)) & 31]).join('');
};
