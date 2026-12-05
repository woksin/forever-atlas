// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CapEstimate } from '../../Agenda/Instances';

export interface LoginReason {
    key: string;
    label: string;
    to: string;
    stale: boolean;
    verify: boolean;
    usesFixture: boolean;
    someUndated: boolean;
    evidenceAt?: Date;
    oldestEvidence: boolean;
    instanceCap?: CapEstimate;
}
