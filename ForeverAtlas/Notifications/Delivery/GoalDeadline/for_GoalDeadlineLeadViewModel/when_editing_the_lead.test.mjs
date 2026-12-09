import assert from 'node:assert/strict';
import test from 'node:test';
import { GoalDeadlineLeadViewModel } from '../GoalDeadlineLeadViewModel.ts';

test('only a changed whole number of 1 to 365 days can be saved', () => {
    const lead = new GoalDeadlineLeadViewModel();
    const saveable = ['7', '365', '1'].map(draft => { lead.change(draft); return lead.canSave(3); });
    const refused = ['3', '0', '366', '2.5', ''].map(draft => { lead.change(draft); return lead.canSave(3); });

    assert.deepEqual(saveable, [true, true, true]);
    assert.deepEqual(refused, [false, false, false, false, false]);
});

test('a refused save reports failure and an untouched draft follows the live value', async () => {
    const lead = new GoalDeadlineLeadViewModel();
    assert.equal(lead.draft(5), '5');
    assert.equal(lead.draft(6), '6');

    lead.change('9');
    await lead.save({ isExecuting: false, execute: async () => ({ isSuccess: false }) }, 5);

    assert.equal(lead.status, 'failed');
    assert.equal(lead.draft(6), '9');
});
