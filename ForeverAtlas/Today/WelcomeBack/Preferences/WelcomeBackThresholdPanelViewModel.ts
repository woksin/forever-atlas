// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetWelcomeBackThreshold } from './Preferences';

const shortestAbsence = 1;
const longestAbsence = 365;

/** Holds the number of days being typed and the feedback of saving it. */
export class WelcomeBackThresholdPanelViewModel {
    draft = '';
    readonly saving = idleFeedback();

    get busy() {
        return this.saving.busy;
    }

    get days() {
        return Number(this.draft);
    }

    get isValid() {
        return /^\d+$/.test(this.draft) && this.days >= shortestAbsence && this.days <= longestAbsence;
    }

    get error() {
        return this.saving.errors.length > 0 ? this.saving.errors.join(' ') : undefined;
    }

    setDraft(draft: string) {
        this.draft = draft;
    }

    async save(command: SetWelcomeBackThreshold, workspaceId: Guid, days: number, failure: string) {
        const saved = await performCommand(this.saving, () => {
            command.workspaceId = workspaceId;
            command.days = days;
            return command.execute();
        }, failure);
        if (saved) this.draft = String(days);
    }
}
