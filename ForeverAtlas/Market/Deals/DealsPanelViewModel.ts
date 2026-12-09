// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../Design/Commands/commandFeedback';
import type { SetDealItemExclusion } from './Excluding/Excluding';

/** Excludes a deal's item from the list and keeps the busy and refusal state of that command. */
@injectable()
export class DealsPanelViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    exclude(command: SetDealItemExclusion, workspaceId: Guid, itemId: number, failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.itemId = itemId;
            command.excluded = true;
            return command.execute();
        }, failure);
    }
}
