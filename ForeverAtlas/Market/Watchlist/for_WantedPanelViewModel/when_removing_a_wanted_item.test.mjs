// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { WantedPanelViewModel } from '../WantedPanelViewModel.ts';

const row = { id: 'a', wanted: { ownerId: 'owner', itemId: 5 } };
const undoToast = () => ({ expected: [], cancelled: 0, expectRemoval(ownerId, itemId) { this.expected.push({ ownerId, itemId }); }, cancel() { this.cancelled++; } });

test('declining the confirmation removes nothing and offers no undo', async () => {
    const viewModel = new WantedPanelViewModel();
    const toast = undoToast();
    let executed = false;

    await viewModel.remove(row, { workspaceId: 'w', command: { execute: async () => { executed = true; return { isSuccess: true }; } }, confirmed: async () => false, undoToast: toast });

    assert.deepEqual({ executed, expected: toast.expected, failed: viewModel.removeFailed, busy: viewModel.busy }, { executed: false, expected: [], failed: false, busy: false });
});

test('a refused removal withdraws the undo offer and says it failed', async () => {
    const viewModel = new WantedPanelViewModel();
    const toast = undoToast();

    await viewModel.remove(row, { workspaceId: 'w', command: { execute: async () => ({ isSuccess: false }) }, confirmed: async () => true, undoToast: toast });

    assert.deepEqual({ expected: toast.expected, cancelled: toast.cancelled, failed: viewModel.removeFailed }, { expected: [{ ownerId: 'owner', itemId: 5 }], cancelled: 1, failed: true });
});
