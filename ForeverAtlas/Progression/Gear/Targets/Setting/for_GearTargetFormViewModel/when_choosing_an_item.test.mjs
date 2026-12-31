// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { GearTargetFormViewModel } from '../GearTargetFormViewModel.ts';

const label = id => `Sword (${id})`;

test('a typed numeric id is accepted but a name or out-of-range number is not', () => {
    const form = new GearTargetFormViewModel();
    const accepts = text => { form.type(text, label); return form.canSave; };

    assert.deepEqual(['19019', 'Thunderfury', '0', '2147483648'].map(accepts), [true, false, false, false]);
});

test('typing after a pick drops the pick, but the label written back by the combo box keeps it', () => {
    const form = new GearTargetFormViewModel();
    form.pick('7');
    form.type(label(7), label);
    assert.equal(form.picked, 7);

    form.type('Swor', label);
    assert.equal(form.picked, undefined);
});

test('a refused save keeps the draft and reports the server message', async () => {
    const form = new GearTargetFormViewModel();
    form.pick('7');
    const command = { execute: async () => ({ isSuccess: false, validationResults: [{ message: 'Slot is taken.' }] }) };

    assert.equal(await form.save(command, 'w', 'c', 'fallback'), false);
    assert.deepEqual(form.saving.errors, ['Slot is taken.']);
    assert.equal(form.picked, 7);
});

test('text committed on leaving the field picks a typed id and keeps an unfinished name', () => {
    const commit = text => {
        const form = new GearTargetFormViewModel();
        form.type(text, label);
        form.pick(text);
        return [form.input, form.itemId, form.canSave];
    };

    assert.deepEqual(commit('9408'), ['9408', 9408, true]);
    assert.deepEqual(commit('Thunder'), ['Thunder', 0, false]);
});
