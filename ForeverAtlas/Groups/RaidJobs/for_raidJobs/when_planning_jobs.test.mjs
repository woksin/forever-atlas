// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { planRaidJobs, raidJobsMessage } from '../raidJobs.ts';

const optionsFor = (candidates, need) => {
    const size = Math.min(need, candidates.length);
    const subsets = candidates.reduce((sets, name) => [...sets, ...sets.map(set => [...set, name])], [[]]);
    return subsets.filter(set => set.length === size);
};

const bruteForceCost = jobs => {
    const options = jobs.map(([need, ...candidates]) => optionsFor(candidates, need));
    const visit = (index, loads) => {
        if (index === options.length) return [...loads.values()].reduce((cost, load) => cost + load ** 2, 0);
        return Math.min(...options[index].map(players => {
            const next = new Map(loads);
            for (const player of players) next.set(player, (next.get(player) ?? 0) + 1);
            return visit(index + 1, next);
        }));
    };
    return visit(0, new Map());
};

for (const [description, jobs] of [
    ['players can share all jobs', [[2, 'A', 'B', 'C'], [2, 'A', 'B', 'C'], [1, 'A', 'B', 'C']]],
    ['a transfer needs two steps', [[1, 'A', 'B'], [1, 'A'], [1, 'B', 'C']]],
    ['some jobs cannot be filled', [[2, 'A', 'B', 'C'], [2, 'A'], [1, 'A', 'B'], [1, 'D'], [2]]],
]) {
    test(`fills every possible place with the least load cost when ${description}`, () => {
        const draft = jobs.map(([need, ...names], index) => `Job ${index}, ${need}: ${names.join(', ')}`).join('\n');
        const { plan } = planRaidJobs(draft);
        const loads = new Map();
        for (const [index, { players }] of plan.jobs.entries()) {
            const [need, ...candidates] = jobs[index];
            assert.equal(players.length, Math.min(need, candidates.length));
            assert.equal(new Set(players).size, players.length);
            for (const player of players) {
                assert.ok(candidates.includes(player));
                loads.set(player, (loads.get(player) ?? 0) + 1);
            }
        }
        assert.equal([...loads.values()].reduce((cost, load) => cost + load ** 2, 0), bruteForceCost(jobs));
    });
}

test('reports missing places, using each eligible player once and keeping the first spelling', () => {
    const { plan } = planRaidJobs('Interrupts, 3: Mira,  mira , Bram\r\nTank: MIRA\r\nCurses:');
    assert.deepEqual(plan, {
        jobs: [
            { name: 'Interrupts', players: ['Mira', 'Bram'], missing: 1 },
            { name: 'Tank', players: ['Mira'], missing: 0 },
            { name: 'Curses', players: [], missing: 1 },
        ],
        players: [{ name: 'Mira', jobs: ['Interrupts', 'Tank'] }, { name: 'Bram', jobs: ['Interrupts'] }],
        missing: 2,
        mostJobs: 2,
    });
    assert.deepEqual(raidJobsMessage(plan, count => `<${count}>`).split('\n'), ['Interrupts: Mira, Bram, <1>', 'Tank: Mira', 'Curses: <1>']);
});

test('breaks ties in input order and includes players without a job', () => {
    const draft = 'Tank: Bram, Mira, Oda\nAdds: Bram, Mira, Oda';
    const result = planRaidJobs(draft);
    assert.deepEqual(result.plan.players, [
        { name: 'Bram', jobs: ['Adds'] }, { name: 'Mira', jobs: ['Tank'] }, { name: 'Oda', jobs: [] },
    ]);
    assert.deepEqual(planRaidJobs(draft), result);
});

test('splits chat lines by UTF-8 bytes without cutting names', () => {
    const job = '界'.repeat(32) + '🐉';
    const players = ['龍', '熊', '鯨'].map(name => name.repeat(32) + '🐉');
    const { plan } = planRaidJobs(`${job}, 3: ${players.join(', ')}`);
    const lines = raidJobsMessage(plan, String).split('\n');
    assert.ok(lines.every(line => Buffer.byteLength(line, 'utf8') <= 255));
    assert.deepEqual(lines, players.map(player => `${job}: ${player}`));
});
