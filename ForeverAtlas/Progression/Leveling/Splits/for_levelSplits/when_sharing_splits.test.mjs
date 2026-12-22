// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { buildSplitsDocument, maxSplitsFileBytes, parseSplitsText, readSplitsFile } from '../splitsFile.ts';

const row = {
    name: 'Character name', id: 'character-id', realm: 'Character realm', extra: 'Unrelated field',
    ruleset: 'PvE', class: 'Death Knight',
    timeline: [
        { level: 1, playedSeconds: 5, isEstimate: false, isCurrent: false, reachedAt: 'A date', name: 'Private' },
        { level: 2, playedSeconds: 12, isEstimate: true, isCurrent: false },
        { level: 3, playedSeconds: 3, isEstimate: false, isCurrent: true },
    ],
};
const shared = { version: 1, ruleset: 'PvE', nickname: 'Runner', levels: [
    { level: 1, seconds: 5, estimated: false }, { level: 2, seconds: 12, estimated: true },
] };

test('exports only the version, known ruleset, default nickname and completed split fields', () => {
    assert.deepEqual(JSON.parse(JSON.stringify(buildSplitsDocument(row))), shared);
});

test('round trips a trimmed, capped nickname and opt-in class without inventing a missing ruleset', async () => {
    const document = buildSplitsDocument({ ...row, ruleset: 'Unknown' }, '   12345678901234567890123456   ', true);
    assert.deepEqual(await readSplitsFile(new Blob([JSON.stringify(document)])), {
        kind: 'accepted', splits: { version: 1, class: 'DEATHKNIGHT', nickname: '123456789012345678901234', levels: shared.levels },
    });
});

const withSplit = (fields) => JSON.stringify({ ...shared, levels: [{ ...shared.levels[0], ...fields }] });
const withDocument = (fields) => JSON.stringify({ ...shared, ...fields });
const refusals = [
    ['oversize text with multibyte characters', 'ø'.repeat(maxSplitsFileBytes / 2 + 1), 'tooLarge'],
    ['an unknown document key', withDocument({ name: 'Private' })],
    ['an unknown split key', withSplit({ realm: 'Private' })],
    ['a __proto__ key', JSON.stringify(shared).replace('"version"', '"__proto__":{},"version"')],
    ['a constructor key', withSplit({ constructor: {} })],
    ['a duplicate level', withDocument({ levels: [shared.levels[0], shared.levels[0]] })],
    ['level zero', withSplit({ level: 0 })],
    ['level above the limit', withSplit({ level: 1001 })],
    ['a fractional level', withSplit({ level: 1.5 })],
    ['negative seconds', withSplit({ seconds: -1 })],
    ['string seconds', withSplit({ seconds: '5' })],
    ['unsafe seconds', withSplit({ seconds: Number.MAX_SAFE_INTEGER + 1 })],
    ['seconds beyond a year', withSplit({ seconds: 31_536_001 })],
    ['a non-boolean estimate flag', withSplit({ estimated: 0 })],
    ['an empty nickname', withDocument({ nickname: '' })],
    ['a nickname longer than 24 characters', withDocument({ nickname: 'a'.repeat(25) })],
    ['a control character', withDocument({ nickname: 'Run\nLap' })],
    ['a bidi control', withDocument({ nickname: 'Run\u202eLap' })],
    ['a zero-width format character', withDocument({ nickname: 'Run\u200bLap' })],
    ['a lone surrogate', withDocument({ nickname: 'Run\ud800Lap' })],
    ['an unknown ruleset', withDocument({ ruleset: 'Unknown' })],
    ['an unknown class', withDocument({ class: 'UNKNOWN' })],
    ['a future version', withDocument({ version: 2 })],
    ['malformed JSON', '{'],
];

for (const [description, input, kind = 'invalidFile'] of refusals) {
    test(`refuses ${description}`, () => assert.deepEqual(parseSplitsText(input), { kind }));
}

test('rejects an oversized file before reading it', async () => {
    let reads = 0;
    const result = await readSplitsFile({ size: maxSplitsFileBytes + 1, arrayBuffer: async () => { reads++; return new ArrayBuffer(0); } });
    assert.deepEqual({ result, reads }, { result: { kind: 'tooLarge' }, reads: 0 });
});

test('refuses invalid UTF-8 rather than inserting a replacement character into the nickname', async () => {
    const file = new Blob(['{"version":1,"nickname":"', new Uint8Array([0xc3, 0x28]), '","levels":[{"level":1,"seconds":0,"estimated":false}]}']);
    assert.deepEqual(await readSplitsFile(file), { kind: 'invalidFile' });
});
