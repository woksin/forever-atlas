// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { normalizeEntry } from '../repeatableShuffle.ts';
import type { Square } from './bingoCard.ts';

export const maxOwnSquares = 60;
export const maxOwnLength = 60;

export interface OwnSquares {
    squares: Square[];
    /** Lines left out because they are longer than {@link maxOwnLength} characters. */
    tooLong: number;
    /** Lines left out because the list already has {@link maxOwnSquares} squares. */
    overLimit: number;
}

const clean = (line: string) => line.replace(/\t/g, ' ').replace(/\p{Cc}/gu, '').trim();

/**
 * One square per line. Empty lines and repeats are dropped, also repeats of the `taken` texts.
 * The id comes from the normalized text, so the same pasted list gives the same list code.
 */
export const parseOwnSquares = (pasted: string, taken: readonly string[] = []): OwnSquares => {
    const seen = new Set(taken.map(normalizeEntry));
    const result: OwnSquares = { squares: [], tooLong: 0, overLimit: 0 };
    for (const text of pasted.split(/\r\n|\r|\n/).map(clean)) {
        const normalized = normalizeEntry(text);
        if (!normalized || seen.has(normalized)) continue;
        seen.add(normalized);
        if ([...text].length > maxOwnLength) result.tooLong++;
        else if (result.squares.length === maxOwnSquares) result.overLimit++;
        else result.squares.push({ id: `own:${normalized}`, text });
    }
    return result;
};

export const squareList = (builtIn: readonly Square[], own: readonly Square[], onlyOwn: boolean): readonly Square[] =>
    onlyOwn ? own : [...builtIn, ...own];
