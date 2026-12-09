// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { MatrixCooldown } from '../../Matrix/Overview/Overview';
import type { RecordProfessionCooldown } from './Record';

/** Which cooldown row is being given a manual ready time, the draft time, and the outcome of recording it. */
export class CooldownTableViewModel {
    editing: string | undefined = undefined;
    readyAt = '';
    feedback = idleFeedback();

    get parsed() {
        return this.readyAt ? new Date(this.readyAt) : undefined;
    }

    get isValid() {
        return !!this.parsed && !Number.isNaN(this.parsed.getTime());
    }

    edit(rowKey: string) {
        this.editing = rowKey;
        this.readyAt = '';
    }

    cancel() {
        this.editing = undefined;
    }

    async save(command: RecordProfessionCooldown, cooldown: MatrixCooldown, failure: string) {
        const recorded = await performCommand(this.feedback, () => {
            command.characterId = cooldown.characterId;
            command.cooldownGroup = cooldown.cooldownGroup;
            command.readyAt = this.parsed!;
            return command.execute();
        }, failure);
        if (recorded) this.editing = undefined;
        return recorded;
    }
}
