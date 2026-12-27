// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { headline, questionText } from '../nightSentences.ts';

const dates = [{ date: '2027-01-14', yes: 7, maybe: 2 }, { date: '2027-01-15', yes: 7, maybe: 2 }];

test('names the best night with its counts', () => {
    assert.equal(headline({ dates, bestDates: ['2027-01-14'] }, 'en-GB'), 'Thursday 14 January works for the most people: 7 yes, 2 maybe');
});

test('lists every tied night', () => {
    assert.equal(headline({ dates, bestDates: ['2027-01-14', '2027-01-15'] }, 'nb'),
        'Torsdag 14. januar og fredag 15. januar passer for flest: 7 ja, 2 kanskje på hver');
});

test('asks for answers when nobody has said yes or maybe', () => {
    assert.equal(headline({ dates, bestDates: [] }, 'en-GB'), 'Nobody has said yes or maybe yet. Answers are needed.');
});

test('asks the question with the dates only', () => {
    assert.equal(questionText(['2027-01-14', '2027-01-15'], 'nb'),
        'Hvilken raidkveld passer for deg?\n- Torsdag 14. januar\n- Fredag 15. januar\nSvar ja, kanskje eller nei for hver kveld.');
});
