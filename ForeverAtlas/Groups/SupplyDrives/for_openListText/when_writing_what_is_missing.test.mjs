import assert from 'node:assert/strict';
import { test } from 'node:test';
import { openListText } from '../openListText.ts';

const line = (itemId, amount, open, members = []) => ({
    need: { itemId, amount }, totals: { open, members }, ownStock: { quantity: 999 }, entries: [],
});
const drive = {
    name: 'Invented raid', date: '2026-12-26', lines: [
        line(13510, 40, 12, [
            { memberId: 'kari', promised: 10 }, { memberId: 'ola', promised: 5 },
            { memberId: 'handed', promised: 0 }, { memberId: 'forgotten', promised: 3 },
        ]),
        line(4306, 20, 20),
        line(19019, 5, 0),
    ],
};
const members = [{ id: 'kari', label: 'Kari' }, { id: 'ola', label: 'Ola' }, { id: 'handed', label: 'Nils' }];
const itemNames = new Map([[13510, 'Invented Flask']]);
const write = (language, withNames) => openListText({ drive, members, itemNames, language, withNames });

test('lists only lines with something missing, without names or own stock', () => {
    assert.equal(write('en', false), 'Invented raid, December 26, 2026\nInvented Flask: 12 of 40\nItem #4306: 20 of 20');
});

test('names open promises when chosen and leaves out forgotten members', () => {
    assert.equal(write('en', true),
        'Invented raid, December 26, 2026\nInvented Flask: 12 of 40 (promised: Kari 10, Ola 5)\nItem #4306: 20 of 20');
});

test('writes the list in Norwegian', () => {
    assert.equal(write('nb', true),
        'Invented raid, 26. desember 2026\nInvented Flask: 12 av 40 (lovet bort: Kari 10, Ola 5)\nGjenstand #4306: 20 av 20');
});

test('writes nothing when nothing is missing', () => {
    assert.equal(openListText({ drive: { ...drive, lines: [line(19019, 5, 0)] }, members, itemNames, language: 'en', withNames: false }), '');
});
