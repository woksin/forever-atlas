// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { refusalMessages } from '../../../Design/Commands/commandFeedback.ts';
import type { CharacterRole } from '../../Roster/Roles/CharacterRole';
import type { AltRosterCoverage } from '../Comparison/Comparison';
import type { SetRosterPlan } from './Setting';

type PlanCommand = ReturnType<typeof SetRosterPlan.use>;

const skillLines = (value: string) => value.split('\n').map(line => line.trim()).filter(Boolean);

/** The roster plan of one character being edited: the drafts and saving them, one save at a time. */
export class RosterPlanEditorViewModel {
    professionsDraft: string | undefined = undefined;
    secondaryDraft: string | undefined = undefined;
    rolesDraft: CharacterRole[] | undefined = undefined;
    busy = false;
    errors: string[] = [];

    professionsOf(character: AltRosterCoverage) {
        return this.professionsDraft ?? character.plan.professions.join('\n');
    }

    secondaryOf(character: AltRosterCoverage) {
        return this.secondaryDraft ?? character.plan.secondarySkills.join('\n');
    }

    rolesOf(character: AltRosterCoverage): readonly CharacterRole[] {
        return this.rolesDraft ?? character.plan.roles;
    }

    setProfessions(value: string) {
        this.professionsDraft = value;
    }

    setSecondary(value: string) {
        this.secondaryDraft = value;
    }

    toggle(character: AltRosterCoverage, role: CharacterRole) {
        const current = this.rolesOf(character);
        this.rolesDraft = current.includes(role) ? current.filter(value => value !== role) : [...current, role];
    }

    /** Resolves with whether the plan was saved. */
    async save(character: AltRosterCoverage, workspaceId: Guid, [command, setValues]: PlanCommand, fallback: string) {
        this.busy = true;
        this.errors = [];
        try {
            setValues({
                workspaceId, characterId: character.id,
                plan: { professions: skillLines(this.professionsOf(character)), secondarySkills: skillLines(this.secondaryOf(character)), roles: [...this.rolesOf(character)] },
            });
            const outcome = await command.execute();
            if (outcome.isSuccess) return true;
            this.errors = refusalMessages(outcome, fallback);
            return false;
        } catch {
            this.errors = [fallback];
            return false;
        } finally {
            this.busy = false;
        }
    }
}
