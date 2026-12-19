import assert from 'node:assert/strict';
import test from 'node:test';
import { HeldAlertRecorder } from '../HeldAlertRecorder.ts';

const workspace = { toString: () => 'workspace' };
const candidate = { key: 'reminder-1', title: 'Reminder due', body: 'Do the thing' };
const today = new Date(2030, 0, 7, 12);
const tomorrow = new Date(2030, 0, 8, 12);
const success = { isSuccess: true, validationResults: [] };
const refused = finding => ({ isSuccess: false, validationResults: [finding] });

const recorderFor = (...results) => {
    const failed = [];
    const sent = [];
    const command = { async execute() {
        sent.push([this.workspaceId.toString(), this.kind, this.key, this.reason, this.at]);
        return results.shift() ?? success;
    } };
    return { recorder: new HeldAlertRecorder(command, id => failed.push(id)), sent, failed };
};

test('records once per workspace, kind, candidate, reason, and local day without coalescing different outcomes', async () => {
    const { recorder, sent } = recorderFor();
    const otherWorkspace = { toString: () => 'other' };
    await Promise.all([
        recorder.record(workspace, 'agenda', candidate, 'quiet-hours', today),
        recorder.record(workspace, 'agenda', candidate, 'quiet-hours', today),
        recorder.record(workspace, 'agenda', candidate, 'permission-blocked', today),
        recorder.record(workspace, 'undercuts', candidate, 'quiet-hours', today),
        recorder.record(otherWorkspace, 'agenda', candidate, 'quiet-hours', today),
        recorder.record(workspace, 'agenda', candidate, 'quiet-hours', tomorrow),
    ]);
    assert.deepEqual(sent, [
        ['workspace', 'agenda', candidate.key, 'quiet-hours', today],
        ['workspace', 'agenda', candidate.key, 'permission-blocked', today],
        ['workspace', 'undercuts', candidate.key, 'quiet-hours', today],
        ['other', 'agenda', candidate.key, 'quiet-hours', today],
        ['workspace', 'agenda', candidate.key, 'quiet-hours', tomorrow],
    ]);
});

for (const { name, results, reportFailure } of [
    { name: 'another tab recorded the same outcome', results: [refused({ reason: 'constraintViolation', reasonDetail: 'browser-alert-held-back' })], reportFailure: false },
    { name: 'the workspace changed during the append but the retry succeeded', results: [refused({ reason: 'concurrencyViolation' }), success], reportFailure: false },
    { name: 'the write was refused', results: [refused({ reason: 'rule' })], reportFailure: true },
]) {
    test(`reports an incomplete delivery log only for a lost write: ${name}`, async () => {
        const { recorder, sent, failed } = recorderFor(...results);
        await recorder.record(workspace, 'agenda', candidate, 'quiet-hours', today);
        assert.equal(sent.length, results.length);
        assert.deepEqual(failed, reportFailure ? ['workspace'] : []);
    });
}
