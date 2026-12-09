// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SavedPlan } from './Listing';

export const planProgress = (saved: SavedPlan) => {
    const { shopping, transfers, craftSteps } = saved.snapshot.plan;
    const total = shopping.length + transfers.length + craftSteps.length;
    const checked = saved.completedSteps.length;
    // Checklist order is purchases, then transfers, then crafts (the saved revision's step indices).
    const completed = new Set(saved.completedSteps);
    const allowances: number[] = [...shopping.map(() => 5), ...transfers.map(() => 5), ...craftSteps.map(() => 10)];
    const minutes = allowances.reduce((sum, allowance, index) => completed.has(index) ? sum : sum + allowance, 0);
    return { total, checked, minutes, percent: total === 0 ? 0 : Math.floor(100 * checked / total) };
};
