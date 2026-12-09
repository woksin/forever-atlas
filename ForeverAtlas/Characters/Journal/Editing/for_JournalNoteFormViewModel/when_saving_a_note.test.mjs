import assert from 'node:assert/strict';
import test from 'node:test';
import { JournalNoteFormViewModel } from '../JournalNoteFormViewModel.ts';

const messages = { failed: 'failed', invalid: 'invalid', refusals: { tooLong: 'Too long' } };
const request = editing => ({ workspaceId: 'w', noteId: 'n', characterId: 'c', details: { text: 't' }, editing, messages });
const command = execute => ({ execute });

test('a new note is added and an existing one edited, never both', async () => {
    const calls = [];
    const add = command(async () => { calls.push('add'); return { isSuccess: true }; });
    const edit = command(async () => { calls.push('edit'); return { isSuccess: true }; });
    const form = new JournalNoteFormViewModel();

    assert.equal(await form.save(request(false), add, edit), true);
    assert.equal(await form.save(request(true), add, edit), true);

    assert.deepEqual(calls, ['add', 'edit']);
});

for (const [name, execute, expected] of [
    ['a known refusal reason', async () => ({ isSuccess: false, validationResults: [{ reasonDetail: 'tooLong' }] }), ['Too long']],
    ['an unknown reason', async () => ({ isSuccess: false, validationResults: [{ reasonDetail: 'constructor' }] }), ['invalid']],
    ['a thrown failure', async () => { throw new Error('offline'); }, ['failed']],
]) {
    test(`a refused save reports ${name} and is not saved`, async () => {
        const form = new JournalNoteFormViewModel();

        const saved = await form.save(request(false), command(execute), command(execute));

        assert.equal(saved, false);
        assert.deepEqual(form.errors, expected);
        assert.equal(form.busy, false);
    });
}
