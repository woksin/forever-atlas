// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** String tags also work in Node's strip-only mode. */
export interface FairBenchInputIssue {
    kind: 'unreadable' | 'role' | 'count' | 'nameLength' | 'playerLimit' | 'duplicate' | 'places' | 'tankNeed' | 'healerNeed' | 'needTotal';
    lines: readonly number[];
}
