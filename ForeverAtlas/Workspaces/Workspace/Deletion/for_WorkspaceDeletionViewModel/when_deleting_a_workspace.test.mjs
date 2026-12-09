import assert from 'node:assert/strict';
import test from 'node:test';
import { WorkspaceDeletionViewModel } from '../WorkspaceDeletionViewModel.ts';

const id = { toString: () => 'workspace-1' };

test('deletion is only offered once the exact phrase is typed', () => {
    const deletion = new WorkspaceDeletionViewModel();
    deletion.confirm('delete');
    assert.equal(deletion.canDelete, false);
    deletion.confirm('DELETE');
    assert.equal(deletion.canDelete, true);
});

for (const [isSuccess, state, remembered] of [[true, 'done', 1], [false, 'failed', 0]]) {
    test(`a ${isSuccess ? 'successful' : 'refused'} deletion sends the phrase, clears it and ${remembered ? 'remembers' : 'does not remember'} the workspace`, async () => {
        const deletion = new WorkspaceDeletionViewModel();
        deletion.confirm('DELETE');
        const command = { execute: async () => ({ isSuccess }) };
        let count = 0;
        await deletion.remove(command, id, () => count++);
        assert.equal(command.confirmation, 'DELETE');
        assert.equal(command.workspaceId, id);
        assert.equal(deletion.state, state);
        assert.equal(deletion.confirmation, '');
        assert.equal(count, remembered);
    });
}

test('a thrown deletion fails and clears the phrase', async () => {
    const deletion = new WorkspaceDeletionViewModel();
    deletion.confirm('DELETE');
    await deletion.remove({ execute: async () => { throw new Error('offline'); } }, id, () => assert.fail());
    assert.equal(deletion.state, 'failed');
    assert.equal(deletion.confirmation, '');
});
