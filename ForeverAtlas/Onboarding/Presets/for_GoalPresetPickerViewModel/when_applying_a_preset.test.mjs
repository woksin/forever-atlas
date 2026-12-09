import assert from 'node:assert/strict';
import test from 'node:test';
import { GoalPresetPickerViewModel } from '../GoalPresetPickerViewModel.ts';

const review = {
    current: { objective: 'balanced', availableMinutes: 60, reserveCopper: 0, maxRisk: 1, avoidedKinds: [], preferredKinds: [],
        goldWeight: 0.6, progressWeight: 0.6, riskWeight: 0.3, preferenceWeight: 0.2, demoteContentAffected: false },
    proposed: { objective: 'gold', preferredKinds: ['farm'] },
};
const commandReturning = outcome => ({ execute: async () => outcome });

test('a successful apply writes the reviewed values and clears busy', async () => {
    const picker = new GoalPresetPickerViewModel();
    const command = commandReturning({ isSuccess: true });

    const applied = await picker.apply(command, 'workspace', review, 'failed');

    assert.equal(applied, true);
    assert.equal(command.workspaceId, 'workspace');
    assert.equal(command.objective, 'gold');
    assert.deepEqual(command.preferredKinds, ['farm']);
    assert.equal(command.availableMinutes, 60);
    assert.equal(picker.busy, false);
    assert.deepEqual(picker.errors, []);
});

test('a refusal shows the server messages, else the fallback; a thrown failure shows the fallback', async () => {
    const picker = new GoalPresetPickerViewModel();

    assert.equal(await picker.apply(commandReturning({ isSuccess: false, validationResults: [{ message: 'Too long' }] }), 'w', review, 'failed'), false);
    assert.deepEqual(picker.errors, ['Too long']);
    assert.equal(await picker.apply(commandReturning({ isSuccess: false, validationResults: [] }), 'w', review, 'failed'), false);
    assert.deepEqual(picker.errors, ['failed']);
    assert.equal(await picker.apply({ execute: async () => { throw new Error('offline'); } }, 'w', review, 'failed'), false);
    assert.deepEqual(picker.errors, ['failed']);
    assert.equal(picker.busy, false);
});

test('nothing is written without a review, and the choice overrides the applied preset', async () => {
    const picker = new GoalPresetPickerViewModel();
    let executed = false;

    assert.equal(await picker.apply({ execute: async () => { executed = true; return { isSuccess: true }; } }, 'w', undefined, 'failed'), false);
    assert.equal(executed, false);
    assert.equal(picker.goalFor('gold'), 'gold');
    picker.choose('progress');
    assert.equal(picker.goalFor('gold'), 'progress');
});
