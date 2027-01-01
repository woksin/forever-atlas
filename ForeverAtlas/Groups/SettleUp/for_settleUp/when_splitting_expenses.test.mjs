// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { test } from 'node:test';
import { planSettleUp } from '../settleUp.ts';
import { settleUpMessage } from '../settleUpMessage.ts';

const names = 'Mira, Bram\nOda';
const planFor = (players, expenses) => {
    const result = planSettleUp(players, expenses);
    assert.equal(result.state, 'ready');
    return result.plan;
};

test('conserves every copper and rotates leftovers by cumulative count and player order', () => {
    const plan = planFor(names, 'Mira: 12g 50s flasks\nOda: 1g2s3c\nBram: 1.5g\nMira: 1c (Oda, Bram)');
    assert.equal(plan.totalPaid, 150204);
    assert.deepEqual(plan.players.map(({ share, extra }) => [share, extra]), [[50068, 1], [50068, 1], [50068, 1]]);
    assert.equal(plan.players.reduce((sum, { share }) => sum + share, 0), plan.totalPaid);
});

test('a restricted expense only charges the named sharers, not an unlisted payer', () => {
    const plan = planFor(names, 'Mira: 3g oil (oda, Bram)');
    assert.deepEqual(plan.players.map(({ paid, share, balance }) => [paid, share, balance]), [
        [30000, 0, 30000], [0, 15000, -15000], [0, 15000, -15000],
    ]);
    assert.deepEqual(plan.payments, [
        { from: 'Bram', to: 'Mira', copper: 15000 }, { from: 'Oda', to: 'Mira', copper: 15000 },
    ]);
});

test('matches exact pairs before the largest-debt settlement', () => {
    const plan = planFor('Mira, Bram, Oda, Venn, Luma', 'Mira: 8c (Oda)\nMira: 1c (Venn)\nBram: 6c (Venn)\nBram: 2c (Luma)');
    assert.deepEqual(plan.payments, [
        { from: 'Oda', to: 'Bram', copper: 8 }, { from: 'Venn', to: 'Mira', copper: 7 }, { from: 'Luma', to: 'Mira', copper: 2 },
    ]);
});

test('breaks transfer ties by player order, clears every balance and respects the payment bound', () => {
    const players = 'Mira, Bram, Oda, Venn, Luma';
    const expenses = 'Bram: 4c (Venn)\nMira: 4c (Oda)\nMira: 1c (Luma)\nBram: 1c (Luma)';
    const plan = planFor(players, expenses);
    assert.deepEqual(plan.payments, [
        { from: 'Oda', to: 'Mira', copper: 4 }, { from: 'Venn', to: 'Bram', copper: 4 },
        { from: 'Luma', to: 'Mira', copper: 1 }, { from: 'Luma', to: 'Bram', copper: 1 },
    ]);
    assert.ok(plan.payments.length <= plan.players.filter(({ balance }) => balance !== 0).length - 1);
    for (const { name, balance } of plan.players) {
        const net = plan.payments.reduce((sum, { from, to, copper }) => sum + (from === name ? -copper : to === name ? copper : 0), 0);
        assert.equal(balance, net);
    }
});

test('an empty draft has no issues; a fully balanced draft needs no payments', () => {
    assert.deepEqual(planSettleUp('', ''), { state: 'empty' });
    assert.deepEqual(planSettleUp(names, '\n '), { state: 'empty' });
    const plan = planFor(names, 'Mira: 1000000g (Mira)');
    assert.equal(plan.totalPaid, 10_000_000_000);
    assert.deepEqual(plan.payments, []);
});

for (const [label, players, expenses, issue] of [
    ['unreadable payment', names, 'Mira: 3g\nOda paid', { field: 'payments', kind: 'unreadable', lines: [2] }],
    ['unreadable or oversized amount', names, ['\nMira: 12', '\nMira: 1000000g 1c'], { field: 'payments', kind: 'amount', lines: [2] }],
    ['unknown payer or sharer', names, ['Bran: 4c', 'Mira: 4c (Bran)'], { field: 'payments', kind: 'unknownPlayer', name: 'Bran', lines: [1] }],
    ['too few players', '\nMira', 'Mira: 3g', { field: 'players', kind: 'tooFewPlayers', lines: [2] }],
    ['overlong name', `Mira, ${'🦉'.repeat(26)}`, 'Mira: 3g', { field: 'players', kind: 'nameLength', lines: [1] }],
    ['duplicate player', 'Míra\nMi\u0301ra , Bram', 'Míra: 3g', { field: 'players', kind: 'duplicate', lines: [1, 2] }],
    ['duplicate sharer', names, 'Mira: 3g (Bram, bram)', { field: 'payments', kind: 'duplicateSharer', lines: [1] }],
    ['player limit', Array.from({ length: 41 }, (_, index) => `Player ${index}`).join('\n'), 'Player 0: 3g',
        { field: 'players', kind: 'playerLimit', lines: [41] }],
    ['payment limit', names, Array(101).fill('Mira: 1c').join('\n'), { field: 'payments', kind: 'paymentLimit', lines: [101] }],
]) {
    test(`withholds the answer for ${label} and identifies the affected lines`, () => {
        for (const draft of [expenses].flat()) {
            assert.deepEqual(planSettleUp(players, draft), { state: 'invalid', issues: [issue] });
        }
    });
}

test('packs chat lines within 255 UTF-8 bytes without cutting a payment', () => {
    const payer = '🦉'.repeat(25);
    const first = '🐱'.repeat(25);
    const second = '🐶'.repeat(25);
    const plan = planFor(`${payer}, ${first}, ${second}`, `${payer}: 3g`);
    const payments = plan.payments.map(({ from, to }) => `${from} sends ${to} 1g`);
    const lines = settleUpMessage(payments, '').split('\n');
    assert.equal(lines.length, 2);
    assert.ok(lines.every(line => Buffer.byteLength(line, 'utf8') <= 255));
    assert.deepEqual(lines.flatMap(line => line.split('; ')), payments);
});
