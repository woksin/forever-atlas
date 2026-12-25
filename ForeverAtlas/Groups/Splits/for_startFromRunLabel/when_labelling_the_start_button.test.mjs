// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { startFromRunLabel } from '../startFromRunLabel.ts';

const text = { startEmpty: 'empty', startOne: 'one', start: 'many {count}' };
const fill = (template, { count }) => template.replace('{count}', String(count));

for (const [count, expected] of [[0, 'empty'], [1, 'one'], [3, 'many 3']]) {
    test(`with ${count} items ticked`, () => assert.equal(startFromRunLabel(count, text, fill), expected));
}
