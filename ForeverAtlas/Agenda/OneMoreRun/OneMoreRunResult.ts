// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { OneMoreRunPlan } from './OneMoreRunPlan';

export type OneMoreRunResult =
    | { state: 'ready'; plan: OneMoreRunPlan }
    | {
        state: 'incomplete';
        runs: { kind: 'unreadable'; entry: string } | { kind: 'tooMany' } | { kind: 'missing' } | undefined;
        stop: 'missing' | 'invalid' | undefined;
        breakInvalid: boolean;
    };
