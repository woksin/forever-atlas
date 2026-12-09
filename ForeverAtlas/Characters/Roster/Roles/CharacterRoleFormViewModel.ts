// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { refusalMessages } from '../../../Design/Commands/commandFeedback.ts';
import type { CharacterDirectoryEntry } from '../Directory/Directory';
import type { CharacterRole } from './CharacterRole';
import type { SetCharacterRoles } from './Roles';

type RolesCommand = ReturnType<typeof SetCharacterRoles.use>;

/** The role checkboxes of one roster entry: the unsaved draft and saving it, one save at a time. */
export class CharacterRoleFormViewModel {
    draft: CharacterRole[] | undefined = undefined;
    busy = false;
    succeeded = false;
    errors: string[] = [];

    rolesOf(stored: readonly CharacterRole[]) {
        return this.draft ?? stored;
    }

    hasChanged(stored: readonly CharacterRole[]) {
        const roles = this.rolesOf(stored);
        return roles.length !== stored.length || roles.some(role => !stored.includes(role));
    }

    toggle(stored: readonly CharacterRole[], role: CharacterRole, checked: boolean) {
        const roles = this.rolesOf(stored);
        this.draft = checked ? [...roles, role] : roles.filter(value => value !== role);
    }

    async save(character: CharacterDirectoryEntry, [command, setValues]: RolesCommand, fallback: string) {
        this.busy = true;
        this.succeeded = false;
        this.errors = [];
        try {
            setValues({ workspaceId: character.workspaceId, characterId: character.id, assignedRoles: [...this.rolesOf(character.roles ?? [])] });
            const outcome = await command.execute();
            if (outcome.isSuccess) {
                this.succeeded = true;
                this.draft = undefined;
                return;
            }
            this.errors = refusalMessages(outcome, fallback);
        } catch {
            this.errors = [fallback];
        } finally {
            this.busy = false;
        }
    }
}
