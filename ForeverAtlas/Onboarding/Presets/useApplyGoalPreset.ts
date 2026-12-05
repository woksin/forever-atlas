// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../Design/useCommandRunner';
import type { GoalValues } from '../../Today/Preferences/Setting/GoalsPanel';
import { PreferencesForWorkspace, SetPlanningPreferences } from '../../Today/Preferences/Setting/Setting';
import { GoalPreset } from './GoalPreset';
import { goalPresets } from './goalPresets';
import { goalPresetText } from './goalPresetText';

// No row is returned for a new workspace. Match PlanningPreferences.Default for the initial write.
const defaults: GoalValues = {
    objective: 'balanced', availableMinutes: 60, reserveCopper: 0, maxRisk: 1,
    avoidedKinds: [], preferredKinds: [], goldWeight: 0.6, progressWeight: 0.6, riskWeight: 0.3,
    preferenceWeight: 0.2, demoteContentAffected: false,
};

const reviewPreset = (goal: GoalPreset, current: GoalValues = defaults) => {
    const preset = goalPresets[goal];
    const proposed = {
        objective: preset.objective,
        preferredKinds: preset.preferredKinds.filter(kind => !current.avoidedKinds.includes(kind)).sort(),
    };
    return { current, proposed };
};

const setPreferences = (command: SetPlanningPreferences, workspaceId: Guid, values: GoalValues) => {
    command.workspaceId = workspaceId;
    command.objective = values.objective;
    command.preferredKinds = values.preferredKinds;
    command.availableMinutes = values.availableMinutes;
    command.reserveCopper = values.reserveCopper;
    command.maxRisk = values.maxRisk;
    command.avoidedKinds = values.avoidedKinds;
    command.goldWeight = values.goldWeight;
    command.progressWeight = values.progressWeight;
    command.riskWeight = values.riskWeight;
    command.preferenceWeight = values.preferenceWeight;
    command.demoteContentAffected = values.demoteContentAffected;
    return command.execute();
};

export const useApplyGoalPreset = (workspaceId: Guid, goal?: GoalPreset) => {
    const text = useTranslation(goalPresetText);
    const [preferences] = PreferencesForWorkspace.use({ workspaceId });
    const [command] = SetPlanningPreferences.use();
    const runner = useCommandRunner(text.failure);
    const unavailable = !preferences.isAuthorized || !preferences.isSuccess || !preferences.isValid;
    const review = !unavailable && preferences.isReady && goal !== undefined
        ? reviewPreset(goal, preferences.data[0])
        : undefined;

    const apply = () => {
        if (!review || runner.busy) return Promise.resolve(false);
        return runner.run(() => setPreferences(command, workspaceId, { ...review.current, ...review.proposed }));
    };

    return { review, unavailable, busy: runner.busy, errors: runner.errors, apply };
};
