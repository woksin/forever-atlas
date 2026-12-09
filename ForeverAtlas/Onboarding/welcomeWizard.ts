// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const getWelcomeWizardControls = (step: number, consent: boolean, source: string) => ({
    back: { disabled: step === 0, to: step - 1 },
    next: step < 4 ? {
        disabled: (step === 1 || step === 2) && !consent && source !== 'demo',
        to: step + 1,
        opensChecklist: step === 3,
    } : undefined,
    withoutConsent: step === 1 && !consent ? {
        demo: { source: 'demo' as const, to: 2 },
        skipTo: 4,
    } : undefined,
    completed: step === 4,
});
