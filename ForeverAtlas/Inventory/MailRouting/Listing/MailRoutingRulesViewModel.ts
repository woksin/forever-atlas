// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { RemoveMailRoutingRule } from '../Removing/Removing';

/** Owns which rule is open for editing and the feedback of removing one. */
@injectable()
export class MailRoutingRulesViewModel {
    editingId: string | undefined = undefined;
    readonly removing = idleFeedback();

    get busy() {
        return this.removing.busy;
    }

    /** The server's refusals as one sentence, when there are any. */
    get error() {
        return this.removing.errors.join(' ') || undefined;
    }

    edit(id: string) {
        this.editingId = id;
    }

    closeEditor() {
        this.editingId = undefined;
    }

    remove(command: RemoveMailRoutingRule, ruleId: RemoveMailRoutingRule['ruleId'], failure: string) {
        return performCommand(this.removing, () => {
            command.ruleId = ruleId;
            return command.execute();
        }, failure);
    }
}
