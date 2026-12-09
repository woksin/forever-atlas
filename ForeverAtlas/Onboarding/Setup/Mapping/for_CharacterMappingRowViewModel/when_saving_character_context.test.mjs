// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { CharacterMappingRowViewModel } from '../CharacterMappingRowViewModel.ts';

for (const { outcome, finish, status, draft } of [
    { outcome: 'acceptance', finish: () => ({ isSuccess: true }), status: 'saved', draft: ['', '', ''] },
    { outcome: 'resolved refusal', finish: () => ({ isSuccess: false }), status: 'failed', draft: ['', '', ''] },
    { outcome: 'rejection', finish: () => { throw new Error(); }, status: 'failed', draft: ['US', 'PvE', 'Alliance'] },
]) {
    test(`submits only missing context and preserves the draft policy on ${outcome}`, async () => {
        const viewModel = new CharacterMappingRowViewModel();
        viewModel.region = 'US';
        viewModel.ruleset = 'PvE';
        viewModel.faction = 'Alliance';
        const character = { id: 'character', region: 'EU', ruleset: 'Unknown', faction: 'Horde' };
        let submitted;
        const command = {
            async execute() {
                const { execute: _, ...payload } = this;
                submitted = payload;
                return finish();
            },
        };

        await viewModel.save('workspace', character, command);

        assert.deepEqual(submitted, { characterId: 'character', workspaceId: 'workspace', region: undefined, ruleset: 'PvE', faction: undefined });
        assert.equal(viewModel.status, status);
        assert.deepEqual([viewModel.region, viewModel.ruleset, viewModel.faction], draft);
    });
}
