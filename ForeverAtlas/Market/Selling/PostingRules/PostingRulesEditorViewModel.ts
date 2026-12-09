// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { RemovePostingRule } from './Removing/Removing';
import type { SetPostingRule } from './Setting/Setting';

/** Saves and removes posting rules and keeps the busy, saved and refusal state of those commands. */
@injectable()
export class PostingRulesEditorViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    save(command: SetPostingRule, workspaceId: Guid, rule: SetPostingRule['rule'], failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.rule = rule;
            return command.execute();
        }, failure);
    }

    remove(command: RemovePostingRule, workspaceId: Guid, scope: RemovePostingRule['scope'], failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.scope = scope;
            return command.execute();
        }, failure);
    }
}
