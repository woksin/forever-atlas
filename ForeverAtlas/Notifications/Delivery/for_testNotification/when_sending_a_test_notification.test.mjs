import assert from 'node:assert/strict';
import test from 'node:test';
import { diagnoseTestNotification } from '../testNotification.ts';

const policy = { quietEnabled: true, startMinute: 1320, endMinute: 420, daysMask: 127, groupingEnabled: true };

const run = state => {
    let shown = 0;
    const report = diagnoseTestNotification({
        permission: 'granted', optedIn: true, policy, quietNow: false, show: () => { shown++; return true; }, ...state,
    });
    return { report, shown };
};

test('quiet hours hold the test and nothing is sent', () => {
    const { report, shown } = run({ quietNow: true });
    assert.equal(report.outcome, 'held-by-quiet-hours');
    assert.equal(report.quietNow, true);
    assert.equal(shown, 0);
});

for (const [permission, outcome] of [['denied', 'permission-denied'], ['default', 'permission-not-asked'], ['unsupported', 'unsupported']]) {
    test(`${permission} permission sends nothing`, () => {
        const { report, shown } = run({ permission });
        assert.equal(report.outcome, outcome);
        assert.equal(shown, 0);
    });
}

test('sends one notification when every gate is open', () => {
    const { report, shown } = run({});
    assert.equal(report.outcome, 'sent');
    assert.equal(shown, 1);
});
