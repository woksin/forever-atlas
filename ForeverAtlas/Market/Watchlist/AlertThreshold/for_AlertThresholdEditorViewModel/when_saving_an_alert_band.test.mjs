// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { AlertThresholdEditorViewModel } from '../AlertThresholdEditorViewModel.ts';

const texts = { cleared: 'cleared', saved: 'saved', failed: 'failed', refused: 'refused' };
const workspaceId = '4f0f6c5e-7d52-4a39-9d2b-0f6a1d6f7c11';

for (const [below, above] of [['200', '100'], ['100', '100'], ['abc', '100'], ['0', '']]) {
    test(`a band of "${below}" and "${above}" is refused without reaching the server`, async () => {
        const editor = new AlertThresholdEditorViewModel();
        let executed = false;
        editor.setBelow(below);
        editor.setAbove(above);

        await editor.save({ execute: async () => { executed = true; return { isSuccess: true }; } }, workspaceId, 'market', 1, texts);

        assert.equal(executed, false);
    });
}

test('a valid band is sent and reported as saved', async () => {
    const editor = new AlertThresholdEditorViewModel();
    const command = { execute: async () => ({ isSuccess: true }) };
    editor.setBelow('100');
    editor.setAbove('200');

    await editor.save(command, workspaceId, 'market', 7, texts);

    assert.deepEqual({ below: command.belowCopper, above: command.aboveCopper, item: command.itemId, text: editor.message?.text }, { below: 100, above: 200, item: 7, text: 'saved' });
});
