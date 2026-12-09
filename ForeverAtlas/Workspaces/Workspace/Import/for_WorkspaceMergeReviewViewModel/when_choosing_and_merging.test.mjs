import assert from 'node:assert/strict';
import test from 'node:test';
import { WorkspaceMergeReviewViewModel } from '../WorkspaceMergeReviewViewModel.ts';

const texts = { refused: 'refused', failed: 'failed' };
const first = { sections: [{ section: 'goals', choices: [0, 1], suggested: 1, alreadyMerged: false, blocked: false, overLimit: false }], warnings: [], unknownSections: [], notMergedSections: [] };
const attached = () => { const vm = new WorkspaceMergeReviewViewModel(); vm.attach(); return vm; };

test('the suggested choices are accepted and a locked section is skipped', () => {
    const vm = attached();
    const locked = { ...first, sections: [{ ...first.sections[0], blocked: true }] };
    assert.deepEqual(vm.acceptedFor(first).choices, { goals: 1 });
    assert.deepEqual(vm.acceptedFor(locked).choices, { goals: 0 });
});

test('a refused re-preview shows the accepted choices again and merge stays possible', async () => {
    const vm = attached();
    await vm.choose(first, 'goals', 0, 'w', 'content', { execute: async () => ({ isSuccess: false, isValid: true, validationResults: [] }) }, texts);
    assert.equal(vm.error, 'refused');
    assert.deepEqual(vm.choicesFor(first), { goals: 1 });
    assert.equal(vm.canConfirm(first), true);
});

test('only the accepted choices that are not skip are merged', async () => {
    const vm = attached();
    const command = { execute: async () => ({ isSuccess: true, response: { sections: [], warnings: [], notMergedSections: [] } }) };
    await vm.confirm(first, 'w', 'content', command, texts);
    assert.deepEqual(command.choices, [{ section: 'goals', choice: 1 }]);
    assert.ok(vm.result);
});

test('a refused merge reports the server message and no result', async () => {
    const vm = attached();
    const command = { execute: async () => ({ isSuccess: false, isValid: false, validationResults: [{ message: 'Stale' }] }) };
    await vm.confirm(first, 'w', 'content', command, texts);
    assert.equal(vm.error, 'Stale');
    assert.equal(vm.result, undefined);
});
