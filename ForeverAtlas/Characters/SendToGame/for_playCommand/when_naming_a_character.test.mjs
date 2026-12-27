// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { playCommand } from '../playCommand.ts';

const aster = { id: '3F9A1C22-0000-4000-8000-000000000001', name: 'Aster' };
const other = { id: '77bb0042-0000-4000-8000-000000000002', name: 'aster' };
const named = name => ({ ...aster, name });

test('a name of its own is used as it is', () => {
    assert.equal(playCommand(aster, [aster, { ...other, name: 'Bjørn' }]), 'ForeverAtlas.Connector play Aster');
    assert.equal(playCommand(named('Bjørn'), []), 'ForeverAtlas.Connector play Bjørn');
});

test('a shared name gets the code the Connector prints, whatever the case', () => {
    assert.equal(playCommand(aster, [aster, other]), 'ForeverAtlas.Connector play "Aster#3f9a1c"');
    assert.equal(playCommand(other, [aster, other]), 'ForeverAtlas.Connector play "aster#77bb00"');
});

test('a name with a space is quoted', () => {
    assert.equal(playCommand(named('Two Words'), []), 'ForeverAtlas.Connector play "Two Words"');
});

test('a name with # gets a code, because the Connector reads the last # as one', () => {
    assert.equal(playCommand(named('A#b'), []), 'ForeverAtlas.Connector play "A#b#3f9a1c"');
});

test('a name a shell could act on gives no command', () => {
    for (const name of ['', '--config', 'a"b', 'a$(b)', 'a`b', 'a;b', 'a\\b', 'a%b', 'a!b', 'a\nb', 'a”b']) {
        assert.equal(playCommand(named(name), []), undefined, JSON.stringify(name));
    }
});
