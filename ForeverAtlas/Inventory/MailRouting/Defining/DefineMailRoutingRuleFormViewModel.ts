// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import { applyRuleInput, type RuleInput } from '../MailRoutingRuleFields';
import type { DefineMailRoutingRule } from './Defining';

/** Owns the feedback of adding one routing rule. */
@injectable()
export class DefineMailRoutingRuleFormViewModel {
    readonly defining = idleFeedback();

    get busy() {
        return this.defining.busy;
    }

    /** The server's refusals as one sentence, when there are any. */
    get error() {
        return this.defining.errors.join(' ') || undefined;
    }

    define(command: DefineMailRoutingRule, workspaceId: DefineMailRoutingRule['workspaceId'], input: RuleInput, failure: string) {
        return performCommand(this.defining, () => {
            command.workspaceId = workspaceId;
            applyRuleInput(command as never, input);
            return command.execute();
        }, failure);
    }
}
