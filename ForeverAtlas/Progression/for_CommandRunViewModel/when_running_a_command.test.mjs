import assert from 'node:assert/strict';
import test from 'node:test';
import { CommandRunViewModel } from '../CommandRunViewModel.ts';

const messages = { notAccepted: 'not accepted', sendFailed: 'send failed' };

for (const [name, execute, accepted, error] of [
    ['accepted', async () => ({ isSuccess: true }), true, undefined],
    ['refused with messages', async () => ({ isSuccess: false, validationResults: [{ message: 'a' }], exceptionMessages: ['b'] }), false, 'a b'],
    ['refused without messages', async () => ({ isSuccess: false }), false, 'not accepted'],
    ['unreachable', async () => { throw new Error('offline'); }, false, 'send failed'],
]) {
    test(`a ${name} command ${accepted ? 'calls after' : 'does not call after'} and shows ${error ?? 'no error'}`, async () => {
        const runner = new CommandRunViewModel();
        let after = 0;

        const result = await runner.run({ execute }, messages, () => { after++; });

        assert.equal(result, accepted);
        assert.equal(after, accepted ? 1 : 0);
        assert.equal(runner.error, error);
        assert.equal(runner.busy, false);
    });
}
