// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { nightSummary, openSplitCount, profileSummary, supplySummary } from '../groupOverview.ts';

const today = new Date(2027, 0, 14, 23, 30);
const poll = (chosenDate, ...dates) => ({ chosenDate, dates: dates.map(date => ({ date })) });
const line = open => ({ totals: { open } });

test('shows the earliest chosen night from today on', () => {
    const polls = [poll('2027-01-21'), poll('2027-01-13'), poll('2027-01-14')];
    assert.deepEqual(nightSummary(polls, today), { kind: 'chosen', night: '2027-01-14' });
});

test('counts a poll as open only while a date can still be chosen', () => {
    assert.deepEqual(nightSummary([poll(undefined, '2027-01-12', '2027-01-13')], today), { kind: 'none' });
    assert.deepEqual(nightSummary([poll(undefined, '2027-01-13', '2027-01-14')], today), { kind: 'open' });
});

test('counts the short lines of the first open drive', () => {
    const drives = [{ name: 'Old', closed: true, lines: [line(9)] }, { name: 'Flasks', closed: false, lines: [line(2), line(0)] }];
    assert.deepEqual(supplySummary(drives), { kind: 'open', name: 'Flasks', count: 1 });
});

test('does not call a drive without lines covered', () => {
    assert.deepEqual(supplySummary([{ name: 'Flasks', closed: false, lines: [] }]), { kind: 'empty', name: 'Flasks' });
});

test('counts a profile that expires soon and not an expired one', () => {
    const board = {
        members: [{ id: 'a' }, { id: 'b' }, { id: 'c' }],
        profiles: [{ memberId: 'a', expired: false, validUntil: '2027-01-15' }, { memberId: 'b', expired: true, validUntil: '2027-01-01' }],
    };
    assert.deepEqual(profileSummary(board, today), { ready: 1, total: 3 });
});

test('leaves out closed and sample splits', () => {
    assert.equal(openSplitCount([{ closed: false, isSample: false }, { closed: true, isSample: false }, { closed: false, isSample: true }]), 1);
});
