import assert from 'node:assert/strict';
import test from 'node:test';
import { WorkspaceImportViewModel, maxBytes } from '../WorkspaceImportViewModel.ts';

const texts = { unreadable: 'unreadable', tooLarge: 'big', refused: 'refused', failed: 'failed', mergeRefused: 'merge refused', defaultName: 'Imported' };
const file = (text, size = text.length) => ({ size, arrayBuffer: async () => new TextEncoder().encode(text).buffer });
const attached = () => { const vm = new WorkspaceImportViewModel(); vm.attach(); return vm; };
const commands = (outcome, executed = []) => ({
    preview: { execute: async () => { executed.push('preview'); return outcome; } },
    mergePreview: { execute: async () => { executed.push('merge'); return outcome; } },
});

test('a file over the limit is refused without being sent', async () => {
    const vm = attached();
    const executed = [];
    await vm.previewFile(async () => file('{}', maxBytes + 1), 'new', undefined, commands({ isSuccess: true }, executed), texts);
    assert.equal(vm.error, 'big');
    assert.deepEqual(executed, []);
    assert.equal(vm.busy, undefined);
});

test('a refused preview shows the server validation message and offers no review', async () => {
    const vm = attached();
    const outcome = { isSuccess: false, isValid: false, validationResults: [{ message: 'Not an export' }] };
    await vm.previewFile(async () => file('{}'), 'new', undefined, commands(outcome), texts);
    assert.equal(vm.error, 'Not an export');
    assert.equal(vm.review, undefined);
});

test('an accepted merge preview is reviewed against the open workspace', async () => {
    const vm = attached();
    const executed = [];
    await vm.previewFile(async () => file('{}'), 'merge', { toString: () => 'w' }, commands({ isSuccess: true, response: { sections: [] } }, executed), texts);
    assert.deepEqual(executed, ['merge']);
    assert.deepEqual(vm.mergeReview?.preview, { sections: [] });
});

test('an import that fails keeps the review and reports the failure', async () => {
    const vm = attached();
    await vm.previewFile(async () => file('{}'), 'new', undefined, commands({ isSuccess: true, response: { sections: [] } }), texts);
    await vm.confirm({ execute: async () => ({ isSuccess: false, isValid: true, validationResults: [] }) }, texts, () => assert.fail());
    assert.equal(vm.error, 'failed');
    assert.ok(vm.review);
});
