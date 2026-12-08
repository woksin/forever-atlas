// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { applyBulkEdit } from '../../../Design/BulkEdit/bulkEdit.ts';
import type { CharacterRole } from './CharacterRole';
import type { ApplyCharacterRolesBulkEdit } from './BulkEditing/BulkEditing';

/** What one confirmed bulk step changes: the characters that are not skipped, and the roles each of them gets. */
export interface CharacterRolesBulkStep {
    workspaceId: ApplyCharacterRolesBulkEdit['workspaceId'];
    characterIds: ApplyCharacterRolesBulkEdit['characterIds'];
    roles: readonly CharacterRole[];
}

/** Sends one bulk step of the roles as a single command, so every character changes or none does. */
export class CharacterRolesBulkEditViewModel {
    /** Fills and executes the command; `expect` gets its correlation for the "Undo all" offer. A refusal keeps the server's messages. */
    apply(command: ApplyCharacterRolesBulkEdit, step: CharacterRolesBulkStep, failure: string, expect: (correlationIds: string[]) => void) {
        command.workspaceId = step.workspaceId;
        command.characterIds = step.characterIds;
        command.assignedRoles = [...step.roles];
        return applyBulkEdit(() => command.execute(), failure, expect);
    }
}
