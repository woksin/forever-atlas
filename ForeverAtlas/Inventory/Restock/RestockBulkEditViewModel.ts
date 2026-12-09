// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { applyBulkEdit } from '../../Design/BulkEdit/bulkEdit';
import type { ApplyRestockBulkEdit } from './BulkEditing/BulkEditing';

/** One restock target as a profile holds it. */
export interface RestockBulkTarget {
    itemId: number;
    itemName: string;
    targetQuantity: number;
    note?: string;
}

/** One profile of a confirmed bulk step: the targets the preview showed and the targets to save. */
export interface RestockBulkProfileChange {
    characterId: string;
    before: readonly RestockBulkTarget[];
    after: readonly RestockBulkTarget[];
}

/** Sends one bulk step of the restock profiles as a single command, so every profile changes or none does. */
export class RestockBulkEditViewModel {
    /** Fills and executes the command; `expect` gets its correlation for the "Undo all" offer. A refusal keeps the server's messages. */
    apply(command: ApplyRestockBulkEdit, workspaceId: Guid, profiles: readonly RestockBulkProfileChange[], failure: string, expect: (correlationIds: string[]) => void) {
        command.workspaceId = workspaceId;
        command.profiles = profiles.map(profile => ({
            characterId: Guid.parse(profile.characterId),
            before: profile.before.map(target => ({ ...target })),
            after: profile.after.map(target => ({ ...target })),
        }));
        return applyBulkEdit(() => command.execute(), failure, expect);
    }
}
