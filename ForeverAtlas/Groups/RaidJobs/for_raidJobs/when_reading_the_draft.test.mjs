// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { planRaidJobs } from '../raidJobs.ts';

const valid = 'Tank: Mira\n';
const numberedJobs = count => Array.from({ length: count }, (_, index) => `Job ${index + 1}: Mira`).join('\n');
const numberedPlayers = count => Array.from({ length: count }, (_, index) => `Player ${index + 1}`).join(', ');

for (const [description, draft, kind, lines] of [
    ['a line cannot be read', `${valid}\nNo colon`, 'unreadable', [3]],
    ['a job name repeats', `${valid}\n tank : Bram`, 'duplicate', [1, 3]],
    ['the need is zero', `${valid}Adds, 0: Bram`, 'need', [2]],
    ['the need is over 40', `${valid}Adds, 41: Bram`, 'need', [2]],
    ['the need is not a whole number', `${valid}Adds, 1.5: Bram`, 'need', [2]],
    ['there are more than 20 jobs', numberedJobs(21), 'jobLimit', [21]],
    ['there are more than 40 players', `${valid}Adds: ${numberedPlayers(40)}`, 'playerLimit', [2]],
    ['a job name has more than 40 characters', `${valid}${'A'.repeat(41)}: Bram`, 'nameLength', [2]],
    ['a player name has more than 100 UTF-8 bytes', `${valid}Adds: ${'界'.repeat(34)}`, 'nameLength', [2]],
]) {
    test(`withholds the plan and identifies the lines when ${description}`, () => {
        assert.deepEqual(planRaidJobs(draft), { state: 'invalid', issues: [{ kind, lines }] });
    });
}

test('accepts the job, need, player and character limits', () => {
    const name = 'M'.repeat(40);
    const names = `${name}, ${numberedPlayers(39)}`;
    const { plan } = planRaidJobs(`${numberedJobs(19).replaceAll('Mira', name)}\nAdds, 40: ${names}`);
    assert.deepEqual([plan.jobs.length, plan.players.length, plan.jobs.at(-1).players.length, plan.missing], [20, 40, 40, 0]);
});
