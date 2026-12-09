// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { RemoveBuyRule } from './Removing/Removing';
import type { SetBuyRule } from './Setting/Setting';

/** Issues the buy-rule commands of one editor and keeps their busy, saved and refusal state. */
@injectable()
export class BuyRulesEditorViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    save(command: SetBuyRule, workspaceId: Guid, rule: SetBuyRule['rule'], failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.rule = rule;
            return command.execute();
        }, failure);
    }

    remove(command: RemoveBuyRule, workspaceId: Guid, scope: RemoveBuyRule['scope'], failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.scope = scope;
            return command.execute();
        }, failure);
    }
}
