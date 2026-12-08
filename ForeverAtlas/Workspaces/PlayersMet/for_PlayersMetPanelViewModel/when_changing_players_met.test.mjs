import assert from 'node:assert/strict';
import test from 'node:test';
import { PlayersMetPanelViewModel } from '../PlayersMetPanelViewModel.ts';

const workspace = { toString: () => 'w' };
const commands = (result, calls = []) => {
    const make = name => ({ execute: async () => { calls.push(name); if (result === 'throw') throw new Error('x'); return result; } });
    return { enable: make('enable'), disable: make('disable'), forget: make('forget') };
};

for (const [result, unavailable, failed] of [
    [{ isSuccess: true }, false, false],
    [{ isSuccess: false, errorCode: 'players-met.storage-unavailable' }, true, false],
    [{ isSuccess: false }, false, true],
    ['throw', false, true],
]) {
    test(`a change outcome ${JSON.stringify(result)} maps to unavailable=${unavailable} failed=${failed} and always refreshes`, async () => {
        const panel = new PlayersMetPanelViewModel();
        panel.ask({ kind: 'all' });
        panel.next();
        await panel.change({ kind: 'all' }, workspace, commands(result));
        assert.equal(panel.unavailable, unavailable);
        assert.equal(panel.failed, failed);
        assert.equal(panel.refresh, 1);
        assert.equal(panel.page, 0);
        assert.equal(panel.pending, undefined);
        assert.equal(panel.busy, false);
    });
}

test('forgetting everyone sends no person while forgetting one sends that person', async () => {
    const panel = new PlayersMetPanelViewModel();
    const set = commands({ isSuccess: true });
    set.forget.person = 7;
    await panel.change({ kind: 'all' }, workspace, set);
    assert.equal(set.forget.person, undefined);
    await panel.change({ kind: 'person', id: 9 }, workspace, set);
    assert.equal(set.forget.person, 9);
});

test('nothing is sent without a workspace', async () => {
    const panel = new PlayersMetPanelViewModel();
    const calls = [];
    await panel.change('enable', undefined, commands({ isSuccess: true }, calls));
    assert.deepEqual(calls, []);
});
