// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SetCommandValues } from '@cratis/arc.react/commands';
import { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { IOrganizeWatchlistItem, OrganizeWatchlistItem } from '../OrganizingItem/OrganizingItem';
import type { ISetWatchlistGroup, SetWatchlistGroup } from '../SettingGroup/SettingGroup';

/** The commands one watchlist group action needs, set up by the view. */
export interface GroupCommands {
    setGroup: SetWatchlistGroup;
    groupValues: SetCommandValues<ISetWatchlistGroup>;
    organize: OrganizeWatchlistItem;
    itemValues: SetCommandValues<IOrganizeWatchlistItem>;
}

/** Which group and watched item are picked, the group name being typed, and the commands that create, rename, delete and organize. */
@injectable()
export class WatchlistGroupsPanelViewModel {
    groupId = '';
    itemId = '';
    draft: string | undefined = undefined;
    awaitingDelete = false;
    readonly feedback: CommandFeedback = idleFeedback();

    get busy() {
        return this.feedback.busy || this.awaitingDelete;
    }

    selectGroup(value: string) {
        this.groupId = value;
        this.draft = undefined;
    }

    selectItem(value: string) {
        this.itemId = value;
    }

    setDraft(value: string) {
        this.draft = value;
    }

    async saveGroup(workspaceId: Guid, existingId: Guid | undefined, name: string, commands: GroupCommands, failure: string) {
        const id = existingId ?? Guid.parse(crypto.randomUUID());
        const saved = await performCommand(this.feedback, () => {
            commands.groupValues({ workspaceId, groupId: id, name });
            return commands.setGroup.execute();
        }, failure);
        if (saved) this.selectGroup(id.toString());
    }

    /** Deletes the group once the user has agreed; `confirmed` asks them. */
    async deleteGroup(workspaceId: Guid, groupId: Guid, confirmed: () => Promise<boolean>, commands: GroupCommands, failure: string) {
        if (this.busy) return;
        this.awaitingDelete = true;
        try {
            if (!await confirmed()) return;
            const deleted = await performCommand(this.feedback, () => {
                commands.groupValues({ workspaceId, groupId, name: undefined });
                return commands.setGroup.execute();
            }, failure);
            if (deleted) this.selectGroup('');
        } finally {
            this.awaitingDelete = false;
        }
    }

    organizeItem(scope: { workspaceId: Guid; marketKey: string }, itemId: number, groupIds: Guid[], tags: string[], confirmSuggestion: boolean, commands: GroupCommands, failure: string) {
        return performCommand(this.feedback, () => {
            commands.itemValues({ ...scope, itemId, organization: { groupIds, tags }, confirmSuggestion });
            return commands.organize.execute();
        }, failure);
    }
}
