// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { idleFeedback, performCommand } from '../commandFeedback.ts';

test('a refusal keeps the server messages and a missing, empty or thrown outcome keeps the fallback sentence', async () => {
    const cases = [
        [async () => ({ isSuccess: false, validationResults: [{ message: 'Too long.' }, { message: 'Taken.' }] }), ['Too long.', 'Taken.']],
        [async () => ({ isSuccess: false, validationResults: [{ message: 'Too long.' }, {}] }), ['Too long.']],
        [async () => ({ isSuccess: false, validationResults: [] }), ['Failed.']],
        [async () => ({ isSuccess: false }), ['Failed.']],
        [async () => { throw new Error('offline'); }, ['Failed.']],
    ];
    for (const [execute, errors] of cases) {
        const feedback = idleFeedback();
        assert.equal(await performCommand(feedback, execute, 'Failed.'), false);
        assert.deepEqual({ busy: feedback.busy, succeeded: feedback.succeeded, errors: feedback.errors }, { busy: false, succeeded: false, errors });
    }
});

test('a success clears an earlier refusal', async () => {
    const feedback = idleFeedback();
    await performCommand(feedback, async () => ({ isSuccess: false }), 'Failed.');

    assert.equal(await performCommand(feedback, async () => ({ isSuccess: true }), 'Failed.'), true);
    assert.deepEqual({ succeeded: feedback.succeeded, errors: feedback.errors }, { succeeded: true, errors: [] });
});
