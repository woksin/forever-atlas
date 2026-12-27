// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { buildCard, completedLines, freeCell, lines } from '../bingoCard.ts';
import { bingoSquares } from '../bingoText.ts';

const squares = Array.from({ length: 48 }, (_, index) => ({ id: `square-${index}`, text: `Square ${index}` }));
const ids = card => card.cells.map(cell => cell?.id);
const card = buildCard('Onyxia night', 'Kari', squares);

// Friends may run different versions of Atlas, so a known card must never change.
test('a known card keeps its squares and code', () => {
    assert.equal(card.code, 'DYWA');
    assert.deepEqual(ids(card).filter(Boolean).map(id => Number(id.slice('square-'.length))),
        [9, 4, 25, 31, 14, 7, 13, 43, 6, 44, 36, 42, 20, 32, 38, 26, 46, 37, 5, 15, 39, 34, 21, 23]);
});

test('a card has 24 different squares and a free middle', () => {
    assert.equal(card.cells.length, 25);
    assert.equal(card.cells[freeCell], null);
    assert.equal(new Set(card.cells.filter(Boolean).map(cell => cell.id)).size, 24);
});

for (const [label, word, name, list] of [
    ['the same input', 'Onyxia night', 'Kari', squares],
    ['other capitals and outer spaces', '  onyxia NIGHT ', ' KARI', squares],
    ['the list in another order', 'Onyxia night', 'Kari', [...squares].reverse()],
]) {
    test(`${label} gives the same card`, () => assert.deepEqual(buildCard(word, name, list), card));
}

test('a differently composed letter gives the same card', () => {
    assert.deepEqual(buildCard('bl\u00e5', 'Kari', squares), buildCard('bla\u030a', 'Kari', squares));
});

for (const [label, word, name] of [['another name', 'Onyxia night', 'Ola'], ['another word', 'Core night', 'Kari']]) {
    test(`${label} gives another card from the same list`, () => {
        const other = buildCard(word, name, squares);
        assert.notDeepEqual(ids(other), ids(card));
        assert.equal(other.code, card.code);
    });
}

test('another list gives another list code', () => {
    assert.notEqual(buildCard('Onyxia night', 'Kari', squares.slice(1)).code, card.code);
    assert.match(card.code, /^[2-9A-HJ-NP-Z]{4}$/);
});

test('English and Norwegian give the same squares in the same places', () => {
    const inLanguage = locale => {
        const texts = bingoSquares.forLocale(locale);
        return buildCard('Onyxia night', 'Kari', Object.entries(texts).map(([id, text]) => ({ id, text })));
    };
    assert.equal(Object.keys(bingoSquares.forLocale('en')).length, 48);
    assert.deepEqual(ids(inLanguage('nb')), ids(inLanguage('en')));
    assert.notEqual(inLanguage('nb').cells[0].text, inLanguage('en').cells[0].text);
});

test('fewer than 24 squares give no card and say how many are missing', () => {
    assert.deepEqual(buildCard('word', 'name', squares.slice(0, 20)), { kind: 'tooFew', missing: 4 });
});

test('there are five rows, five columns and two diagonals', () => {
    assert.equal(new Set(lines.map(line => line.join())).size, 12);
});

for (const line of [
    [0, 1, 2, 3, 4], [5, 6, 7, 8, 9], [10, 11, 13, 14], [15, 16, 17, 18, 19], [20, 21, 22, 23, 24],
    [0, 5, 10, 15, 20], [1, 6, 11, 16, 21], [2, 7, 17, 22], [3, 8, 13, 18, 23], [4, 9, 14, 19, 24],
    [0, 6, 18, 24], [4, 8, 16, 20],
]) {
    test(`ticking ${line.join(' ')} completes that line and no other`, () => {
        const found = completedLines(new Set(line));
        assert.equal(found.length, 1);
        assert.deepEqual(found[0].filter(cell => cell !== freeCell), line.filter(cell => cell !== freeCell));
    });
}
