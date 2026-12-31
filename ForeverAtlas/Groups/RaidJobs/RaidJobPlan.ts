// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface RaidJobPlan {
    jobs: readonly { name: string; players: readonly string[]; missing: number }[];
    players: readonly { name: string; jobs: readonly string[] }[];
    missing: number;
    mostJobs: number;
}
