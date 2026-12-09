// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { trackCommand } from '../../commandRun';
import type { SetPvpBonusWeekNote } from './NoteSetting';

/** Owns the busy and refused state of saving or removing the player's PvP bonus-week note. */
export class PvpBonusWeekNotePanelViewModel {
    busy = false;
    error: string | undefined = undefined;

    clear() {
        this.error = undefined;
    }

    save(command: SetPvpBonusWeekNote, workspaceId: Guid, date: string | undefined, note: string | undefined, failure: string) {
        return trackCommand(this, () => {
            command.workspaceId = workspaceId as never;
            command.resetDate = date as never;
            command.text = note as never;
            return command.execute();
        }, failure);
    }
}
