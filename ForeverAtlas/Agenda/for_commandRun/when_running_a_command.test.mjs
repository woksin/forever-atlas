import assert from 'node:assert/strict';
import test from 'node:test';
import { trackCommand } from '../commandRun.ts';

for (const [name, execute, succeeded, error] of [
    ['succeeds', async () => ({ isSuccess: true }), true, undefined],
    ['is refused with messages', async () => ({ isSuccess: false, validationResults: [{ message: 'Too long.' }, { message: 'Empty.' }] }), false, 'Too long. Empty.'],
    ['is refused without messages', async () => ({ isSuccess: false, validationResults: [] }), false, 'Failed'],
    ['throws', async () => { throw new Error('offline'); }, false, 'Failed'],
]) {
    test(`a command that ${name} reports ${succeeded ? 'success' : 'its refusal'} and is no longer busy`, async () => {
        const state = { busy: false, error: 'earlier' };
        const pending = trackCommand(state, execute, 'Failed');
        assert.equal(state.busy, true);
        assert.equal(state.error, undefined);

        assert.equal(await pending, succeeded);
        assert.equal(state.busy, false);
        assert.equal(state.error, error);
    });
}
