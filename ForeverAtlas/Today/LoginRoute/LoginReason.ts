// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { LoginPriority } from './LoginPriority';

export interface LoginReason {
    key: string;
    characterId: string;
    label: string;
    to: string;
    priority: LoginPriority;
    stale?: boolean;
    usesFixture?: boolean;
    someUndated?: boolean;
    evidenceAt?: Date;
    deadline?: Date;
    adviceRank?: number;
    adviceMinutes?: number;
}
