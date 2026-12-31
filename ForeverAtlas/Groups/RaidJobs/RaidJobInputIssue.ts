// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** String tags also work in Node's strip-only mode. */
export interface RaidJobInputIssue {
    kind: 'unreadable' | 'need' | 'nameLength' | 'jobLimit' | 'playerLimit' | 'duplicate';
    lines: readonly number[];
}
