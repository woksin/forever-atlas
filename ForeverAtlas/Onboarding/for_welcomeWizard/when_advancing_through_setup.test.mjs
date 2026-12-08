// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { getWelcomeWizardControls } from '../welcomeWizard.ts';

for (const { consent, source, disabled } of [
    { consent: false, source: 'atlas', disabled: true },
    { consent: true, source: 'atlas', disabled: false },
    { consent: false, source: 'demo', disabled: false },
]) {
    for (const { step, to } of [{ step: 1, to: 2 }, { step: 2, to: 3 }]) {
        test(`consent ${consent} and source ${source} make advancing from step ${step} disabled: ${disabled}`, () => {
            const { next } = getWelcomeWizardControls(step, consent, source);

            assert.deepEqual(next, { disabled, to, opensChecklist: false });
        });
    }
}

test('at privacy without consent, choosing demo changes the source and skipping goes to the checklist', () => {
    const { withoutConsent } = getWelcomeWizardControls(1, false, 'atlas');

    assert.deepEqual(withoutConsent, { demo: { source: 'demo', to: 2 }, skipTo: 4 });
});
