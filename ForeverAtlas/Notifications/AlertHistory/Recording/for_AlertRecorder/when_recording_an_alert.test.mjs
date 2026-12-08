import assert from 'node:assert/strict';
import test from 'node:test';
import { AlertRecorder } from '../AlertRecorder.ts';

const workspace = { toString: () => 'workspace-1' };
const candidate = { key: 'goal-1', title: 'Goal', body: 'Due soon' };
const settle = () => new Promise(resolve => setTimeout(resolve, 0));

const commandReturning = (...results) => {
    const command = { executions: 0, async execute() { return results[this.executions++]; } };
    return command;
};

test('a concurrency refusal is decided once more on fresh state and is not reported as lost', async () => {
    const failed = [];
    const command = commandReturning({ isSuccess: false, validationResults: [{ reason: 'concurrencyViolation' }] }, { isSuccess: true, validationResults: [] });

    new AlertRecorder(command, id => failed.push(id)).record(workspace, 'goals', candidate, new Date());
    await settle();

    assert.equal(command.executions, 2);
    assert.deepEqual(failed, []);
});

test('a refusal that is not a concurrency violation reports the workspace history as incomplete', async () => {
    const failed = [];
    const command = commandReturning({ isSuccess: false, validationResults: [{ reason: 'other' }] });

    new AlertRecorder(command, id => failed.push(id)).record(workspace, 'goals', candidate, new Date());
    await settle();

    assert.equal(command.executions, 1);
    assert.deepEqual(failed, ['workspace-1']);
});
