import assert from 'node:assert/strict';
import test from 'node:test';
import { DateOnly } from '@cratis/fundamentals';
import { TargetEditorViewModel } from '../TargetEditorViewModel.ts';

for (const [date, now, expected] of [
    ['2099-01-01', '2026-03-01T00:00:00Z', []],
    ['2029-03-01', '2024-02-29T00:30:00Z', ['2029-03-01']],
    ['2029-03-02', '2024-02-29T00:30:00Z', []],
    ['2101-01-01', '2096-01-01T00:00:00Z', []],
]) {
    test(`local Undo ${expected.length ? 'restores' : 'does not restore'} ${date} at ${now}`, async () => {
        const editor = new TargetEditorViewModel();
        const restored = [];
        await editor.clearTarget({ level: 50, date: DateOnly.parse(date) }, {
            set: async value => { restored.push(value.date.toString()); return true; },
            clear: async () => true,
        });

        await editor.undo(new Date(now));

        assert.deepEqual(restored, expected);
    });
}
