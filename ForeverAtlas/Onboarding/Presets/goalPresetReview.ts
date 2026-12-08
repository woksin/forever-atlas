// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { GoalValues } from '../../Today/Preferences/Setting/GoalsPanel';
import { GoalPreset } from './GoalPreset';
import { goalPresets } from './goalPresets';

// No row is returned for a new workspace. Match PlanningPreferences.Default for the initial write.
const defaults: GoalValues = {
    objective: 'balanced', availableMinutes: 60, reserveCopper: 0, maxRisk: 1,
    avoidedKinds: [], preferredKinds: [], goldWeight: 0.6, progressWeight: 0.6, riskWeight: 0.3,
    preferenceWeight: 0.2, demoteContentAffected: false,
};

/** The planning preferences a preset would change: the current values and the proposed objective and preferred kinds. */
export const reviewPreset = (goal: GoalPreset, current: GoalValues = defaults) => {
    const preset = goalPresets[goal];
    const proposed = {
        objective: preset.objective,
        preferredKinds: preset.preferredKinds.filter(kind => !current.avoidedKinds.includes(kind)).sort(),
    };
    return { current, proposed };
};

export type PresetReview = ReturnType<typeof reviewPreset>;
