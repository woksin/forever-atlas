import assert from 'node:assert/strict';
import test from 'node:test';
import { getToastSnapshot } from '@cratis/components/Notifications';
import { DateOnly } from '@cratis/fundamentals';
import { TargetEditorViewModel } from '../TargetEditorViewModel.ts';

for (const operation of ['clear', 'replace']) {
    test(`local Undo stops offering to restore an expired target after ${operation}`, async t => {
        const editor = new TargetEditorViewModel();
        t.after(() => editor.detached());
        const previous = { level: 50, date: DateOnly.parse('2026-02-27') };
        let restores = 0;
        const commands = { set: async () => { restores++; return true; }, clear: async () => true };
        if (operation === 'clear') {
            await editor.clearTarget(previous, commands);
        } else {
            editor.open(previous);
            editor.prepareSave({ level: 51, date: DateOnly.parse('2026-03-05') });
            editor.saved(commands);
        }

        const midnight = new Date('2026-03-01T00:00:00Z');
        assert.equal(editor.canUndo(new Date(midnight.getTime() - 1)), true);
        assert.equal(editor.canUndo(midnight), false);
        editor.offer('Target updated', 'Undo', midnight);
        const success = getToastSnapshot().find(toast => toast.id === editor.notification);
        assert.equal(success?.severity, 'success');
        assert.equal(success.action, undefined);
        await editor.undo(midnight);
        assert.equal(restores, 0);
    });
}
