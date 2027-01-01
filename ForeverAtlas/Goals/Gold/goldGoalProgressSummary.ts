// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { GoldGoalProgress } from './Progress/Progress';

type GoalAmount = Pick<GoldGoalProgress, 'observedCopper' | 'targetCopper'>;

export const goldGoalPercent = ({ observedCopper, targetCopper }: GoalAmount) =>
    observedCopper == null ? undefined : Math.min(100, Math.floor((observedCopper / targetCopper) * 100));

export const goldGoalProgressSummary = (goals: readonly GoalAmount[]) => ({
    count: goals.length,
    percent: goals.length === 1 ? goldGoalPercent(goals[0]) : undefined,
});
