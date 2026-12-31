// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { keepMessage, passMessage } from '../keepOrPassMessages.ts';

const text = { keep: 'keep {item}', give: 'give {item}', rank: 'rank {rank}', wearing: 'use {wearing}', even: '{weeks} weeks', keepEnd: 'end', giveEnd: 'noted' };
const all = { item: 'Polearm', rank: 1, wearing: 'Spike', evenWeeks: 7 };

test('keeping gives every reason', () => assert.equal(keepMessage(text, all), 'keep Polearm rank 1 use Spike 7 weeks end'));
test('keeping leaves out what is not known', () => assert.equal(keepMessage(text, { item: 'Polearm', wearing: '' }), 'keep Polearm end'));
test('a wait of one week is no argument', () => assert.equal(keepMessage(text, { item: 'Polearm', evenWeeks: 1 }), 'keep Polearm end'));
test('passing says what was given up', () => assert.equal(passMessage(text, all), 'give Polearm rank 1 noted'));
