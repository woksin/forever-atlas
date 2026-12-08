// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { CharacterRolesBulkEditViewModel } from '../CharacterRolesBulkEditViewModel.ts';

const step = { workspaceId: 'w', characterIds: ['a', 'b'], roles: [1, 2] };

test('an applied step fills the command and offers its correlation for undo', async () => {
    const command = { execute: async () => ({ isSuccess: true, correlationId: 'correlation' }) };
    const expected = [];

    const outcome = await new CharacterRolesBulkEditViewModel().apply(command, step, 'failed', ids => expected.push(...ids));

    assert.deepEqual(
        { workspaceId: command.workspaceId, characterIds: command.characterIds, assignedRoles: command.assignedRoles },
        { workspaceId: 'w', characterIds: ['a', 'b'], assignedRoles: [1, 2] },
    );
    assert.deepEqual(expected, ['correlation']);
    assert.equal(outcome.error, undefined);
});

for (const [name, execute, error] of [
    ['server messages', async () => ({ isSuccess: false, validationResults: [{ message: 'Character not found in this workspace.' }] }), 'Character not found in this workspace.'],
    ['no messages', async () => ({ isSuccess: false, validationResults: [] }), 'failed'],
    ['a thrown failure', async () => { throw new Error('offline'); }, 'failed'],
]) {
    test(`a refused step offers no undo and shows ${name}`, async () => {
        const expected = [];

        const outcome = await new CharacterRolesBulkEditViewModel().apply({ execute }, step, 'failed', ids => expected.push(...ids));

        assert.equal(outcome.error, error);
        assert.deepEqual(expected, []);
    });
}
