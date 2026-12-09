// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { CraftQueueViewModel } from '../CraftQueueViewModel.ts';

const plan = {
    shopping: [{}],
    transfers: [{}],
    craftSteps: [
        { crafterId: 'tailor', crafterName: 'Tailor', isIntermediate: false, order: 1 },
        { crafterId: 'smith', crafterName: 'Smith', isIntermediate: true, order: 1 },
        { crafterId: 'tailor', crafterName: 'Tailor', isIntermediate: true, order: 2 },
    ],
};

const visibleProgress = (queue, currentPlan = plan) => queue.queueFor(currentPlan, [2]).visibleSteps
    .map(({ index, order, checked }) => ({ index, order, checked }));

test('filtering keeps the saved checklist indices and queue numbers after sorting', () => {
    const queue = new CraftQueueViewModel();
    queue.chooseCrafter('tailor');

    assert.deepEqual(visibleProgress(queue), [
        { index: 4, order: 2, checked: false },
        { index: 2, order: 3, checked: true },
    ]);
});

test('a pending completion blocks a second command and an archived queue does not send one', async () => {
    const queue = new CraftQueueViewModel();
    const { promise, resolve } = Promise.withResolvers();
    const requests = [];
    const execute = (...request) => {
        requests.push(request);
        return promise;
    };

    const pending = queue.setCompletion(false, 4, true, execute);
    await queue.setCompletion(false, 2, false, execute);
    resolve({ isSuccess: true });
    await pending;
    await queue.setCompletion(true, 2, false, execute);

    assert.deepEqual(requests, [[4, true]]);
});

test('an unsuccessful completion keeps the draft and saved progress, and can be retried', async () => {
    for (const execute of [async () => ({ isSuccess: false }), async () => { throw new Error(); }]) {
        const queue = new CraftQueueViewModel();
        queue.chooseCrafter('tailor');

        await queue.setCompletion(false, 2, false, execute);
        assert.deepEqual({ failure: queue.hasProgressFailure, canRetry: queue.canSetCompletion(false), visible: visibleProgress(queue) }, {
            failure: true, canRetry: true,
            visible: [{ index: 4, order: 2, checked: false }, { index: 2, order: 3, checked: true }],
        });

        await queue.setCompletion(false, 2, false, async () => ({ isSuccess: true }));
        assert.equal(queue.hasProgressFailure, false);
    }
});
