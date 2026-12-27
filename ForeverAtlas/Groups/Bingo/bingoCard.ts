// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { listCode, normalizeEntry, repeatableShuffle } from '../repeatableShuffle.ts';

/** One square of a list. The id decides where it lands; the text is only shown. */
export interface Square {
    id: string;
    text: string;
}

export const cardWidth = 5;
export const squaresPerCard = 24;
/** The middle cell, which is free and always counts as ticked. */
export const freeCell = 12;

export type Card =
    /** 25 cells, row by row, with null for the free one. The code is the same for everyone with the same list. */
    | { kind: 'card'; cells: (Square | null)[]; code: string }
    | { kind: 'tooFew'; missing: number };

const listIds = (squares: readonly Square[]) => [...new Set(squares.map(square => square.id))].sort();

/** Everything that decides a card. Two equal keys give the same card. */
export const cardKey = (word: string, name: string, squares: readonly Square[]) =>
    JSON.stringify([normalizeEntry(word), normalizeEntry(name), listIds(squares)]);

export const buildCard = (word: string, name: string, squares: readonly Square[]): Card => {
    const ids = listIds(squares);
    if (ids.length < squaresPerCard) return { kind: 'tooFew', missing: squaresPerCard - ids.length };
    const shuffled = repeatableShuffle(cardKey(word, name, squares), ids);
    const byId = new Map(squares.map(square => [square.id, square]));
    const cells: (Square | null)[] = shuffled.slice(0, squaresPerCard).map(id => byId.get(id)!);
    cells.splice(freeCell, 0, null);
    return { kind: 'card', cells, code: listCode(ids) };
};

const places = Array.from({ length: cardWidth }, (_, index) => index);

/** Five rows, five columns and two diagonals, as cell indexes. */
export const lines: readonly (readonly number[])[] = [
    ...places.map(row => places.map(column => row * cardWidth + column)),
    ...places.map(column => places.map(row => row * cardWidth + column)),
    places.map(step => step * (cardWidth + 1)),
    places.map(step => (step + 1) * (cardWidth - 1)),
];

export const completedLines = (ticked: ReadonlySet<number>) =>
    lines.filter(line => line.every(cell => cell === freeCell || ticked.has(cell)));

/** The card as plain text, row by row, for a friend without Atlas. */
export const formatCard = (heading: string, cells: readonly { text: string; ticked: boolean }[]) => [
    heading,
    ...places.map(row => cells.slice(row * cardWidth, (row + 1) * cardWidth)
        .map(cell => `[${cell.ticked ? 'x' : ' '}] ${cell.text}`).join('\n')),
].join('\n\n');
