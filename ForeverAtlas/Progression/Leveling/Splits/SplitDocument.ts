// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SharedSplit } from './SharedSplit';

export interface SplitDocument {
    version: 1;
    ruleset?: string;
    class?: string;
    nickname: string;
    levels: SharedSplit[];
}
