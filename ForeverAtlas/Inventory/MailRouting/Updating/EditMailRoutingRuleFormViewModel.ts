// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import { applyRuleInput, type RuleInput } from '../MailRoutingRuleFields';
import type { UpdateMailRoutingRule } from './Updating';

/** Owns the feedback of changing one routing rule. */
@injectable()
export class EditMailRoutingRuleFormViewModel {
    readonly updating = idleFeedback();

    get busy() {
        return this.updating.busy;
    }

    /** The server's refusals as one sentence, when there are any. */
    get error() {
        return this.updating.errors.join(' ') || undefined;
    }

    update(command: UpdateMailRoutingRule, ruleId: UpdateMailRoutingRule['ruleId'], input: RuleInput, failure: string) {
        return performCommand(this.updating, () => {
            command.ruleId = ruleId;
            applyRuleInput(command as never, input);
            return command.execute();
        }, failure);
    }
}
