import assert from 'node:assert/strict';
import test from 'node:test';
import { EncounterNoteFormViewModel } from '../EncounterNoteFormViewModel.ts';

const outcome = (isSuccess, rejects = false) => ({ execute: async () => { if (rejects) throw new Error('offline'); return { isSuccess }; } });

test('an accepted save is reported as saved and a refused or failed one as failed', async () => {
    const accepted = new EncounterNoteFormViewModel();
    await accepted.save(outcome(true));
    assert.deepEqual([accepted.saved, accepted.failed, accepted.busy], [true, false, false]);

    for (const command of [outcome(false), outcome(false, true)]) {
        const refused = new EncounterNoteFormViewModel();
        await refused.save(command);
        assert.deepEqual([refused.saved, refused.failed, refused.busy], [false, true, false]);
    }
});

test('a removal clears the saved notice and reports whether it went through', async () => {
    const form = new EncounterNoteFormViewModel();
    await form.save(outcome(true));

    assert.equal(await form.remove(outcome(true)), true);
    assert.equal(form.saved, false);
});
