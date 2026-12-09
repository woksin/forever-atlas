// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { GoalValues } from '../../Today/Preferences/Setting/GoalsPanel';
import type { SetPlanningPreferences } from '../../Today/Preferences/Setting/Setting';
import type { GoalPreset } from './GoalPreset';
import type { PresetReview } from './goalPresetReview';

type PreferencesCommand = Pick<SetPlanningPreferences, 'workspaceId' | 'objective' | 'preferredKinds' | 'availableMinutes' | 'reserveCopper'
    | 'maxRisk' | 'avoidedKinds' | 'goldWeight' | 'progressWeight' | 'riskWeight' | 'preferenceWeight' | 'demoteContentAffected' | 'execute'>;

/** Owns the preset choice and the one in-flight apply of a mounted picker; a refusal keeps the server's messages. */
export class GoalPresetPickerViewModel {
    chosen: GoalPreset | undefined = undefined;
    busy = false;
    errors: string[] = [];

    /** The preset the picker shows: the user's choice, else the one already applied. */
    goalFor(applied?: GoalPreset) {
        return this.chosen ?? applied;
    }

    choose(goal: GoalPreset) {
        this.chosen = goal;
    }

    /** Writes the reviewed preferences; resolves whether it succeeded. `fallback` is shown when the refusal carries no message. */
    async apply(command: PreferencesCommand, workspaceId: Guid, review: PresetReview | undefined, fallback: string) {
        if (!review || this.busy) return false;
        const values: GoalValues = { ...review.current, ...review.proposed };
        this.busy = true;
        this.errors = [];
        try {
            this.fill(command, workspaceId, values);
            const outcome = await command.execute();
            if (outcome.isSuccess) return true;
            const messages = (outcome.validationResults ?? []).map(result => result.message).filter((message): message is string => !!message);
            this.errors = messages.length > 0 ? messages : [fallback];
            return false;
        } catch {
            this.errors = [fallback];
            return false;
        } finally {
            this.busy = false;
        }
    }

    private fill(command: PreferencesCommand, workspaceId: Guid, values: GoalValues) {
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
    }
}
