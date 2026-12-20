// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { trackCommand } from '../../Agenda/commandRun';
import type { AddGroupMember } from './Adding/Adding';
import type { ForgetGroupMember } from './Forgetting/Forgetting';

/** The longest label the server accepts. */
export const maxLabelLength = 40;

/** Owns the busy and refused state of adding and forgetting group members. */
export class GroupMembersScreenViewModel {
    busy = false;
    error: string | undefined = undefined;

    add(command: AddGroupMember, workspaceId: string, label: string, failure: string) {
        return trackCommand(this, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            // The id is opaque and made here; the label is the only thing the player chooses.
            command.memberId = Guid.create() as never;
            command.label = label.trim();
            return command.execute();
        }, failure);
    }

    forget(command: ForgetGroupMember, workspaceId: string, memberId: Guid, failure: string) {
        return trackCommand(this, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.memberId = memberId as never;
            return command.execute();
        }, failure);
    }
}
