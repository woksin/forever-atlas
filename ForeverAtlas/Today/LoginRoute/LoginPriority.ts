// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Lower values go first. This is urgency, not an estimate of gold. */
export enum LoginPriority {
    Expiring,
    Due,
    Upkeep,
    TodayPick,
    Verify,
}
