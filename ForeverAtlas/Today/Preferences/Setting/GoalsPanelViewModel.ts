// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { props } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetPlanningPreferences } from './Setting';

const copperPerGold = 10000;
const shortestSession = 5;
const longestSession = 480;

/** The goals and constraints of the advisor as the form edits them. */
export interface GoalValues {
    objective: string;
    availableMinutes: number;
    reserveCopper: number;
    maxRisk: number;
    avoidedKinds: string[];
    preferredKinds: string[];
    goldWeight: number;
    progressWeight: number;
    riskWeight: number;
    preferenceWeight: number;
    demoteContentAffected: boolean;
}

const goldOf = (values: GoalValues) => String(values.reserveCopper / copperPerGold);

/** Holds the draft of the advisor's goals and the feedback of saving them. */
@injectable()
export class GoalsPanelViewModel {
    values: GoalValues;
    reserveGold: string;
    readonly saving = idleFeedback();

    constructor(@props initial: { applied: GoalValues }) {
        this.values = initial.applied;
        this.reserveGold = goldOf(initial.applied);
    }

    get busy() {
        return this.saving.busy;
    }

    get reserve() {
        return Number(this.reserveGold);
    }

    get reserveIsValid() {
        return Number.isFinite(this.reserve) && this.reserve >= 0;
    }

    get timeIsValid() {
        return this.values.availableMinutes >= shortestSession && this.values.availableMinutes <= longestSession;
    }

    get isValid() {
        return this.reserveIsValid && this.timeIsValid;
    }

    /** Saved goals arrive with the advice; the form follows them. */
    follow(applied: GoalValues) {
        this.values = applied;
        this.reserveGold = goldOf(applied);
    }

    setReserveGold(reserveGold: string) {
        this.reserveGold = reserveGold;
    }

    set(change: Partial<GoalValues>) {
        this.values = { ...this.values, ...change };
    }

    toggle(list: 'avoidedKinds' | 'preferredKinds', kind: string) {
        const other = list === 'avoidedKinds' ? 'preferredKinds' : 'avoidedKinds';
        const current = this.values;
        this.values = {
            ...current,
            [list]: current[list].includes(kind) ? current[list].filter(entry => entry !== kind) : [...current[list], kind],
            [other]: current[other].filter(entry => entry !== kind),
        };
    }

    async save(command: SetPlanningPreferences, workspaceId: Guid, failure: string, onSaved: () => void) {
        const values = this.values;
        const saved = await performCommand(this.saving, () => {
            command.workspaceId = workspaceId;
            command.objective = values.objective;
            command.availableMinutes = values.availableMinutes;
            command.reserveCopper = Math.round(this.reserve * copperPerGold);
            command.maxRisk = values.maxRisk;
            command.avoidedKinds = values.avoidedKinds;
            command.preferredKinds = values.preferredKinds;
            command.goldWeight = values.goldWeight;
            command.progressWeight = values.progressWeight;
            command.riskWeight = values.riskWeight;
            command.preferenceWeight = values.preferenceWeight;
            command.demoteContentAffected = values.demoteContentAffected;
            return command.execute();
        }, failure);
        if (saved) onSaved();
    }
}
