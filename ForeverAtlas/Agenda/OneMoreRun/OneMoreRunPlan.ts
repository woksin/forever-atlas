// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { OneMoreRunVerdict } from './OneMoreRunVerdict';

export interface OneMoreRunPlan {
    verdict: OneMoreRunVerdict;
    fit: number;
    total: number;
    /** Minutes until the stop time, before the break is taken off. */
    untilStop: number;
    /** Times are minutes since today's midnight and can extend past it. */
    typicalEnd: number;
    latestTypicalStart: number | undefined;
    latestLongestStart: number | undefined;
    typicalRuns: number;
}
