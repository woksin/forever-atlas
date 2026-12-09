import assert from 'node:assert/strict';
import test from 'node:test';
import { TalentPlansViewModel } from '../TalentPlansViewModel.ts';

const ids = { workspaceId: 'w', characterId: 'c' };
const build = { id: 'b1', name: 'Arms' };
const commandOf = execute => [{ execute }, () => {}];

test('a removed build closes its dialog', async () => {
    const panel = new TalentPlansViewModel();
    panel.edit({ kind: 'delete', build });

    const removed = await panel.removeBuild(ids, commandOf(async () => ({ isSuccess: true })), build.id, 'failed');

    assert.equal(removed, true);
    assert.equal(panel.editing, undefined);
});

test('a refused rename keeps the dialog and the draft name with the server message', async () => {
    const panel = new TalentPlansViewModel();
    panel.edit({ kind: 'rename', build });
    panel.setName(' Fury ');

    await panel.renameBuild(ids, commandOf(async () => ({ isSuccess: false, validationResults: [{ message: 'Name taken' }] })), build.id, 'failed');

    assert.deepEqual(panel.errors, ['Name taken']);
    assert.equal(panel.editing?.kind, 'rename');
    assert.equal(panel.name, ' Fury ');
    assert.equal(panel.busy, false);
});

test('a blank rename is not sent', async () => {
    const panel = new TalentPlansViewModel();
    panel.edit({ kind: 'rename', build });
    panel.setName('  ');
    let sent = false;

    await panel.renameBuild(ids, commandOf(async () => { sent = true; return { isSuccess: true }; }), build.id, 'failed');

    assert.equal(sent, false);
});
