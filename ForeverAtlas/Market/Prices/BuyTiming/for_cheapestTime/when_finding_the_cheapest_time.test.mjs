// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { cheapestTime } from '../cheapestTime.ts';

const cell = (day, hour, priceIndex) => ({ day, hour, priceIndex });

for (const [name, cells, expected] of [
    ['the lowest time below the median', [cell(0, 1, 0.98), cell(2, 5, 0.9), cell(3, 5, 0.9)], cell(2, 5, 0.9)],
    ['nothing without enough scans', [cell(0, 1, undefined)], undefined],
    ['nothing when every time is at or above the median', [cell(0, 1, 1), cell(0, 2, 1.2), cell(0, 3, 0.9999)], undefined],
]) test(name, () => assert.deepEqual(cheapestTime(cells), expected));
