import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import { setImmediate } from 'node:timers/promises';
import { test } from 'node:test';
import ts from 'typescript';
import { whenClaimed } from './given/notificationHistory.mjs';

// Use the real dispatcher, substituting the IndexedDB boundary and the clock's quiet-hours decision.
const substitutes = {
    './notificationHistory': new URL('./given/notificationHistory.mjs', import.meta.url).href,
    './Delivery/isQuietTime': 'data:text/javascript,export const isQuietTime = policy => policy.quietEnabled',
};
const categoryModule = new URL('../NotificationCategory.ts', import.meta.url).href;
const hook = registerHooks({
    resolve(specifier, context, next) {
        if (context.parentURL?.endsWith('/dispatchNotifications.ts') && Object.hasOwn(substitutes, specifier)) {
            return next(substitutes[specifier], context);
        }
        return next(specifier.startsWith('.') && !/\.[a-z]+$/.test(specifier) ? `${specifier}.ts` : specifier, context);
    },
    load(url, context, next) {
        if (url !== categoryModule) return next(url, context);
        const { outputText } = ts.transpileModule(readFileSync(new URL(url), 'utf8'), {
            compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2020 },
        });
        return { format: 'module', source: outputText, shortCircuit: true };
    },
});
const { createDispatcher, notificationWorkspaceId } = await import('../dispatchNotifications.ts');
hook.deregister();

const candidate = { key: 'reminder', title: 'Reminder due', body: 'Craft', characterId: 'character' };

const replaceGlobal = (t, property, value) => {
    const previous = Object.getOwnPropertyDescriptor(globalThis, property);
    Object.defineProperty(globalThis, property, { configurable: true, value });
    t.after(() => {
        if (previous) Object.defineProperty(globalThis, property, previous);
        else delete globalThis[property];
    });
};

const givenDispatcher = (t, { permission = 'granted', quiet = false, quietAfterClaim = false } = {}) => {
    const workspaceId = { toString: () => t.name };
    const shown = [];
    const history = [];
    const held = [];
    const Notification = class {
        static permission = permission;
        constructor(_, { tag }) { shown.push(tag); }
    };
    let flush;
    replaceGlobal(t, 'window', { Notification, setTimeout: callback => { flush = callback; return 1; } });
    replaceGlobal(t, 'Notification', Notification);
    replaceGlobal(t, 'localStorage', { getItem: key => key === `forever-atlas.agenda.notifications.${workspaceId}` ? 'on' : null });

    let quietEnabled = quiet;
    if (quietAfterClaim) whenClaimed(workspaceId.toString(), () => { quietEnabled = true; });
    const dispatcher = createDispatcher(workspaceId, {
        policy: () => ({ quietEnabled, groupingEnabled: false }),
        text: () => ({ testTitle: 'Test', testBody: 'Test body' }),
        navigate: () => {},
        record: (_, __, row) => history.push(row.characterId),
        recordHeld: (_, __, row, reason) => held.push([row.key, reason]),
    });
    const announce = async () => {
        flush = undefined;
        dispatcher.announce('agenda', [candidate]);
        flush?.();
        // The stub claim/hold promises complete in the microtask queue of this turn.
        await setImmediate();
    };
    return { dispatcher, announce, shown, history, held, Notification };
};

for (const [outcome, options, shown, held] of [
    ['shown', {}, 1, []],
    ['held at claim', { quiet: true }, 0, [[candidate.key, 'quiet-hours']]],
    ['held after claim', { quietAfterClaim: true }, 0, [[candidate.key, 'quiet-hours']]],
]) {
    test(`records the character's history and the right delivery outcome when ${outcome}`, async t => {
        const run = givenDispatcher(t, options);
        await run.announce();
        assert.deepEqual({ shown: run.shown.length, history: run.history, held: run.held }, { shown, history: [candidate.characterId], held });
    });
}

for (const permission of ['denied', 'default']) {
    test(`records only a retryable block while permission is ${permission}`, async t => {
        const run = givenDispatcher(t, { permission });
        await run.announce();
        assert.deepEqual([run.shown, run.history, run.held], [[], [], [[candidate.key, 'permission-blocked']]]);

        run.Notification.permission = 'granted';
        await run.announce();
        assert.deepEqual({ shown: run.shown.length, history: run.history, held: run.held }, {
            shown: 1, history: [candidate.characterId], held: [[candidate.key, 'permission-blocked']],
        });
    });
}

test('test delivery displays without writing either record', t => {
    const run = givenDispatcher(t);
    assert.equal(run.dispatcher.sendTest().outcome, 'sent');
    assert.deepEqual([run.shown.length, run.history, run.held], [1, [], []]);
});

test('demo workspaces do not enable notification dispatch', () => {
    assert.equal(notificationWorkspaceId({ isDemo: true, id: { toString: () => 'demo' } }), undefined);
});
