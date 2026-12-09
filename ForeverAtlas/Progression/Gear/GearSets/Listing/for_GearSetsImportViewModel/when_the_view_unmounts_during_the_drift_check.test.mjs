import assert from 'node:assert/strict';
import test from 'node:test';
import { GearSetsImportViewModel } from '../GearSetsImportViewModel.ts';

test('a file chosen before unmount is not previewed after unmount', async () => {
    const viewModel = new GearSetsImportViewModel();
    viewModel.attach();
    let previews = 0;
    const port = { command: { execute: async () => { previews++; return { isSuccess: true }; } }, clear: () => {} };
    const ports = {
        refusesDrift: async () => { viewModel.detach(); return false; },
        clearDrift: () => {},
        workspaceId: 'w',
        characterId: 'c',
        preview: port,
        import: port,
    };
    const file = { name: 'sets.lua', size: 1, arrayBuffer: async () => new TextEncoder().encode('x').buffer };

    await viewModel.choose(file, ports, {});

    assert.equal(previews, 0);
    assert.equal(viewModel.review, undefined);
});
