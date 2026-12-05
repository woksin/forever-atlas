// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SavedPlan } from './Listing';

export const planProgress = (saved: SavedPlan) => {
    const { shopping, transfers, craftSteps } = saved.snapshot.plan;
    const total = shopping.length + transfers.length + craftSteps.length;
    const checked = saved.completedSteps.length;
    return { total, checked, percent: total === 0 ? 0 : Math.floor(100 * checked / total) };
};
