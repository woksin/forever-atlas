import assert from 'node:assert/strict';
import test from 'node:test';
import { NotificationDeliverySettingsViewModel } from '../NotificationDeliverySettingsViewModel.ts';

const policy = {
    quietEnabled: true,
    startMinute: 1320,
    endMinute: 420,
    daysMask: 127,
    groupingEnabled: true,
};
const workspaceId = '710efaaf-ddf9-4055-9add-6081b53122a5';

const commandThat = execute => ({
    execute() {
        const { execute: _, ...payload } = this;
        return execute(payload);
    },
});

for (const { label, patch, readOnly } of [
    { label: 'read-only settings', readOnly: true },
    { label: 'a blank time even with quiet hours off', patch: { quietEnabled: false, start: '' } },
    { label: 'equal quiet hours', patch: { end: '22:00' } },
    { label: 'quiet hours without weekdays', patch: { daysMask: 0 } },
]) {
    test(`does not submit ${label}`, async () => {
        const viewModel = new NotificationDeliverySettingsViewModel();
        if (patch) viewModel.change(patch);
        let calls = 0;

        await viewModel.save(policy, workspaceId, readOnly ?? false, commandThat(async () => {
            calls++;
            return { isSuccess: true };
        }));

        assert.equal(calls, 0);
    });
}

for (const { label, fail } of [
    { label: 'refusal', fail: () => ({ isSuccess: false }) },
    { label: 'rejection', fail: () => { throw new Error(); } },
]) {
    test(`keeps edits across a ${label} and a successful retry`, async () => {
        const viewModel = new NotificationDeliverySettingsViewModel();
        viewModel.change({ start: '23:15' });
        viewModel.toggleDay(policy, 0);
        viewModel.toggleDay(policy, 6);
        const updated = { ...policy, startMinute: 1200, endMinute: 480, daysMask: 1, groupingEnabled: false };
        const submissions = [];
        let resolve;
        const first = viewModel.save(updated, workspaceId, false, commandThat(values => {
            submissions.push(values);
            return new Promise(done => { resolve = done; }).then(fail);
        }));

        assert.equal(viewModel.stateFor(updated, false).disabled, true);
        const retry = commandThat(async values => { submissions.push(values); return { isSuccess: true }; });
        await viewModel.save(updated, workspaceId, false, retry);
        resolve();
        await first;
        assert.equal(viewModel.feedback, 'failed');
        await viewModel.save({ ...updated, endMinute: 540 }, workspaceId, false, retry);
        assert.equal(viewModel.feedback, 'saved');

        const expected = { workspaceId, quietEnabled: true, startMinute: 1395, endMinute: 480, daysMask: 62, groupingEnabled: false };
        assert.deepEqual(submissions, [expected, { ...expected, endMinute: 540 }]);
        assert.equal(viewModel.stateFor(updated, false).draft.start, '23:15');
    });
}

test('allows equal times and no selected weekdays with quiet hours off', async () => {
    const viewModel = new NotificationDeliverySettingsViewModel();
    viewModel.change({ quietEnabled: false, end: '22:00', daysMask: 0 });
    let submitted;

    await viewModel.save(policy, workspaceId, false, commandThat(async values => {
        submitted = values;
        return { isSuccess: true };
    }));

    assert.deepEqual(submitted, { ...policy, workspaceId, quietEnabled: false, endMinute: 1320, daysMask: 0 });
});
