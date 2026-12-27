// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { addNames, drawOrder, maxNames, namesCode, parseNames } from '../fairDraw.ts';

const names = ['Kari', 'Ola', 'Bjørn', 'Åse', 'Two Words'];
const lower = order => order.map(name => name.toLowerCase().normalize('NFC'));

// Two people may run different versions of Atlas, so a known draw must never change.
test('a known draw keeps its order and code', () => {
    assert.deepEqual(drawOrder(names, 'Murloc'), ['Ola', 'Two Words', 'Åse', 'Kari', 'Bjørn']);
    assert.equal(namesCode(names), 'UZ84');
});

for (const [label, list, word] of [
    ['names in another order', [...names].reverse(), 'Murloc'],
    ['other capitals and spacing', ['KARI', ' ola ', 'BJØRN', 'åse', 'two   words'], '  mURLOC '],
    ['differently composed letters', ['Kari', 'Ola', 'Bjørn', 'A\u030ase', 'Two Words'], 'Murloc'],
]) {
    test(`${label} gives the same draw and code`, () => {
        assert.deepEqual(lower(drawOrder(parseNames(list.join('\n')).names, word)), lower(drawOrder(names, 'Murloc')));
        assert.equal(namesCode(list), namesCode(names));
    });
}

test('one name more gives another code', () => assert.notEqual(namesCode([...names, 'Per']), namesCode(names)));

test('each name is first about equally often', () => {
    const first = new Map(names.map(name => [name, 0]));
    for (let word = 0; word < 5000; word++) {
        const [winner] = drawOrder(names, `word ${word}`);
        first.set(winner, first.get(winner) + 1);
    }
    for (const [name, count] of first) assert.ok(count > 850 && count < 1150, `${name}: ${count}`);
});

test('names are split by line, comma and semicolon, and empty ones are left out', () => {
    assert.deepEqual(parseNames(' Kari, Ola;\r\n\n  Two   Words ,').names, ['Kari', 'Ola', 'Two Words']);
});

test('a repeated name counts once and is reported', () => {
    assert.deepEqual(parseNames('Kari\nOla\nkari\nKARI'), { names: ['Kari', 'Ola'], repeated: ['Kari'], overLimit: 0 });
});

test('names over the limit are left out and counted', () => {
    const { names: kept, overLimit } = parseNames(Array.from({ length: maxNames + 2 }, (_, index) => `Name ${index}`).join('\n'));
    assert.equal(kept.length, maxNames);
    assert.equal(overLimit, 2);
});

test('adding members keeps what is written and skips those already there', () => {
    assert.equal(addNames('kari, Per', ['Kari', 'Ola']), 'kari, Per\nOla');
    assert.equal(addNames('', ['Kari', 'Ola']), 'Kari\nOla');
});
