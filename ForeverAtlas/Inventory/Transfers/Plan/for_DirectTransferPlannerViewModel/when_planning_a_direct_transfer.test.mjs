// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { DirectTransferPlannerViewModel } from '../DirectTransferPlannerViewModel.ts';

const recipients = [{ characterId: 'recipient' }];
const draftForRecipient = () => {
    const planner = new DirectTransferPlannerViewModel();
    planner.editRecipient('recipient');
    return planner;
};
const submit = (planner, locations = recipients) =>
    planner.submit('workspace', 42, planner.findRecipientId(locations));
const requestFor = (planner, locations = recipients) =>
    planner.requestFor(planner.findRecipientId(locations));

test('a request uses the submitted scope and returns unchanged when its recipient is observed again', () => {
    const planner = draftForRecipient();
    planner.editQuantity('1e4');
    assert.equal(requestFor(planner), undefined);

    submit(planner);
    assert.equal(requestFor(planner, []), undefined);
    assert.deepEqual(requestFor(planner), { workspaceId: 'workspace', itemId: 42, recipientId: 'recipient', quantity: 10000 });
});

test('either draft edit clears the submitted request', () => {
    for (const edit of [planner => planner.editQuantity('2'), planner => planner.editRecipient('recipient')]) {
        const planner = draftForRecipient();
        submit(planner);

        edit(planner);

        assert.equal(requestFor(planner), undefined);
    }
});

test('a missing recipient or invalid quantity does not create a request', () => {
    for (const { quantity, locations } of [
        { quantity: '1', locations: [] },
        ...['', '0', '1.5', '10001'].map(quantity => ({ quantity, locations: recipients })),
    ]) {
        const planner = draftForRecipient();
        planner.editQuantity(quantity);

        submit(planner, locations);

        assert.equal(requestFor(planner), undefined);
    }
});
