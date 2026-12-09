// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { DisablePlayersMet } from './Disabling/Disabling';
import type { EnablePlayersMet } from './Enabling/Enabling';
import type { ForgetPlayersMet } from './Forgetting/Forgetting';

export type Removal = { kind: 'disable' | 'all' } | { kind: 'person'; id: number };
export type PlayersMetAction = 'enable' | Removal;

export interface PlayersMetCommands {
    enable: EnablePlayersMet;
    disable: DisablePlayersMet;
    forget: ForgetPlayersMet;
}

export const pageSize = 100;

/** Owns paging, the pending confirmation and the outcome of Players Met changes. */
export class PlayersMetPanelViewModel {
    page = 0;
    refresh = 0;
    pending: Removal | undefined = undefined;
    busy = false;
    failed = false;
    unavailable = false;

    ask(removal: Removal) { this.pending = removal; }
    dismiss() { this.pending = undefined; }
    previous() { this.page--; }
    next() { this.page++; }

    /** A read the server refused or could not serve: inactive workspaces are refused with 404. */
    queryUnavailable() { this.unavailable = true; }
    queryFailed() { this.failed = true; }

    async change(action: PlayersMetAction, workspaceId: Guid | undefined, commands: PlayersMetCommands) {
        if (!workspaceId || this.busy) return;
        this.busy = true;
        this.failed = false;
        try {
            const command = action === 'enable' ? commands.enable : action.kind === 'disable' ? commands.disable : commands.forget;
            if (action !== 'enable' && action.kind !== 'disable') (command as ForgetPlayersMet).person = action.kind === 'person' ? action.id : undefined;
            command.workspaceId = workspaceId;
            const result = await command.execute();
            if (result.errorCode === 'players-met.storage-unavailable') this.unavailable = true;
            else if (!result.isSuccess) this.failed = true;
        } catch { this.failed = true; }
        finally {
            this.page = 0;
            this.refresh++;
            this.pending = undefined;
            this.busy = false;
        }
    }
}
