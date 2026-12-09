import assert from 'node:assert/strict';
import test from 'node:test';
import { RaidPrepAssignmentFormViewModel } from '../Assigning/RaidPrepAssignmentFormViewModel.ts';
import { RaidPrepChecklistViewModel } from '../Readiness/RaidPrepChecklistViewModel.ts';
import { RaidPrepRestockViewModel } from '../Restocking/RaidPrepRestockViewModel.ts';
import { RaidPrepTemplateEditorViewModel } from '../Templates/RaidPrepTemplateEditorViewModel.ts';

const cases = [
    ['restock', () => new RaidPrepRestockViewModel(), 'add'],
    ['assignment', () => new RaidPrepAssignmentFormViewModel(), 'assign'],
    ['template', () => new RaidPrepTemplateEditorViewModel(), 'save'],
    ['checklist', () => new RaidPrepChecklistViewModel(), 'setChecked'],
];

for (const [name, create, action] of cases) {
    test(`${name}: shows the server's refusal text, else the fallback, and is not busy afterwards`, async () => {
        const refusedWithReason = create();
        const refusedWithoutReason = create();
        const thrown = create();

        await refusedWithReason[action]({ execute: async () => ({ isSuccess: false, validationResults: [{ message: 'Not yours' }, { message: 'Try later' }] }) }, 'Failed');
        await refusedWithoutReason[action]({ execute: async () => ({ isSuccess: false, validationResults: [] }) }, 'Failed');
        await thrown[action]({ execute: async () => { throw new Error('offline'); } }, 'Failed');

        assert.equal(refusedWithReason.error, 'Not yours Try later');
        assert.equal(refusedWithoutReason.error, 'Failed');
        assert.equal(thrown.error, 'Failed');
        assert.deepEqual([refusedWithReason.busy, refusedWithoutReason.busy, thrown.busy], [false, false, false]);
    });

    test(`${name}: an accepted command clears an earlier refusal`, async () => {
        const model = create();
        await model[action]({ execute: async () => ({ isSuccess: false }) }, 'Failed');

        assert.equal(await model[action]({ execute: async () => ({ isSuccess: true }) }, 'Failed'), true);
        assert.equal(model.error, undefined);
    });
}
