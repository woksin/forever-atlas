import assert from 'node:assert/strict';
import { test } from 'node:test';
import { supplySentence } from '../supplySentence.ts';

for (const [state, totals, expected] of [
    ['open', { open: 20, promised: 12, extra: 0 }, 'Still need 20 of 40'],
    ['covered', { open: 0, promised: 15, extra: 0 }, 'All 40 covered, 15 not handed in yet'],
    ['done', { open: 0, promised: 0, extra: 0 }, 'All 40 handed in'],
    ['extra', { open: 0, promised: 15, extra: 5 }, 'All 40 covered, 15 not handed in yet · 5 extra'],
]) {
    test(`says where a line stands when it is ${state}`, () => assert.equal(supplySentence(totals, 40, 'en'), expected));
}
