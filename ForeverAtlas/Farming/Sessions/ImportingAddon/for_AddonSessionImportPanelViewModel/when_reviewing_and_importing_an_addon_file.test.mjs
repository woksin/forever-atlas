import assert from 'node:assert/strict';
import test from 'node:test';
import { AddonSessionImportPanelViewModel, PendingAction } from '../AddonSessionImportPanelViewModel.ts';

const text = { tooLarge: 'too large', unreadable: 'unreadable', previewFailed: 'preview failed', importFailed: 'import failed', unauthorized: 'unauthorized' };
const workspaceId = '11111111-1111-1111-1111-111111111111';
const row = { sessionId: { toString: () => 'session-1' }, report: { characterName: 'Aria', endedAt: undefined } };
const accepted = { isSuccess: true, isAuthorized: true, isValid: true, validationResults: [] };

const fileOf = (content, size = content.length) => ({ name: 'sessions.lua', size, arrayBuffer: async () => new TextEncoder().encode(content).buffer });

const collaborators = (overrides = {}) => {
    const calls = { preview: 0, import: 0, cleared: [] };
    const io = {
        workspaceId,
        refuses: async () => false,
        confirm: async () => true,
        previewCommand: { workspaceId: undefined, content: '', execute: async () => { calls.preview++; return { ...accepted, response: { rows: [row] } }; } },
        clearPreviewCommand: () => calls.cleared.push('preview'),
        importCommand: { workspaceId: undefined, sessionId: undefined, content: '', execute: async () => { calls.import++; return accepted; } },
        clearImportCommand: () => calls.cleared.push('import'),
        ...overrides,
    };
    return { io, calls };
};

test('a file over the size limit is refused before it is read or previewed', async () => {
    const viewModel = new AddonSessionImportPanelViewModel();
    const { io, calls } = collaborators();
    await viewModel.choose(fileOf('x', 16 * 1024 * 1024 + 1), io, text);
    assert.equal(viewModel.error, text.tooLarge);
    assert.equal(calls.preview, 0);
    assert.equal(viewModel.busy, false);
});

test('a drift refusal stops the preview without an error', async () => {
    const viewModel = new AddonSessionImportPanelViewModel();
    const { io, calls } = collaborators({ refuses: async () => true });
    await viewModel.choose(fileOf('data'), io, text);
    assert.equal(calls.preview, 0);
    assert.equal(viewModel.error, undefined);
    assert.equal(viewModel.review, undefined);
    assert.equal(viewModel.pending, undefined);
});

for (const [name, outcome, expected] of [
    ['an unauthorized caller', { isSuccess: false, isAuthorized: false, isValid: true, validationResults: [] }, text.unauthorized],
    ['server refusal messages', { isSuccess: false, isAuthorized: true, isValid: false, validationResults: [{ message: 'one' }, { message: '' }, { message: 'two' }] }, 'one two'],
    ['a failure without messages', { isSuccess: false, isAuthorized: true, isValid: false, validationResults: [] }, text.previewFailed],
    ['a success without a response', { ...accepted }, text.previewFailed],
]) {
    test(`a preview refused by ${name} keeps no review and shows the error`, async () => {
        const viewModel = new AddonSessionImportPanelViewModel();
        const { io, calls } = collaborators();
        io.previewCommand.execute = async () => outcome;
        await viewModel.choose(fileOf('data'), io, text);
        assert.equal(viewModel.error, expected);
        assert.equal(viewModel.review, undefined);
        assert.deepEqual(calls.cleared, ['preview']);
    });
}

test('an unreadable file reports the unreadable message', async () => {
    const viewModel = new AddonSessionImportPanelViewModel();
    const { io } = collaborators();
    await viewModel.choose({ name: 'a.lua', size: 2, arrayBuffer: async () => new Uint8Array([0xff, 0xfe]).buffer }, io, text);
    assert.equal(viewModel.error, text.unreadable);
});

test('a successful preview fills the command and keeps the review', async () => {
    const viewModel = new AddonSessionImportPanelViewModel();
    const { io } = collaborators();
    await viewModel.choose(fileOf('data'), io, text);
    assert.equal(io.previewCommand.content, 'data');
    assert.equal(io.previewCommand.workspaceId.toString(), workspaceId);
    assert.equal(viewModel.review.fileName, 'sessions.lua');
    assert.equal(viewModel.review.content, 'data');
});

test('a confirmed import marks the session accepted and clears the command', async () => {
    const viewModel = new AddonSessionImportPanelViewModel();
    const { io, calls } = collaborators();
    await viewModel.choose(fileOf('data'), io, text);
    await viewModel.confirmImport(row, io, text);
    assert.equal(calls.import, 1);
    assert.equal(io.importCommand.sessionId, row.sessionId);
    assert.equal(io.importCommand.content, 'data');
    assert.ok(viewModel.acceptedIds.has('session-1'));
    assert.deepEqual(calls.cleared, ['preview', 'import']);
    assert.equal(viewModel.pending, undefined);
});

test('a declined confirmation imports nothing', async () => {
    const viewModel = new AddonSessionImportPanelViewModel();
    const { io, calls } = collaborators({ confirm: async () => false });
    await viewModel.choose(fileOf('data'), io, text);
    await viewModel.confirmImport(row, io, text);
    assert.equal(calls.import, 0);
    assert.equal(viewModel.acceptedIds.size, 0);
});

test('a confirmation that outlives the panel does not import', async () => {
    const viewModel = new AddonSessionImportPanelViewModel();
    const { io, calls } = collaborators();
    await viewModel.choose(fileOf('data'), io, text);
    io.confirm = async () => { viewModel.detached(); return true; };
    await viewModel.confirmImport(row, io, text);
    assert.equal(calls.import, 0);
});

test('a refused import shows the failure and does not mark the session accepted', async () => {
    const viewModel = new AddonSessionImportPanelViewModel();
    const { io } = collaborators();
    await viewModel.choose(fileOf('data'), io, text);
    io.importCommand.execute = async () => ({ isSuccess: false, isAuthorized: true, isValid: true, validationResults: [] });
    await viewModel.confirmImport(row, io, text);
    assert.equal(viewModel.error, text.importFailed);
    assert.equal(viewModel.acceptedIds.size, 0);
});

test('a second action while one is pending is ignored', async () => {
    const viewModel = new AddonSessionImportPanelViewModel();
    const { io, calls } = collaborators();
    viewModel.pending = PendingAction.Preview;
    await viewModel.choose(fileOf('data'), io, text);
    assert.equal(calls.preview, 0);
});
