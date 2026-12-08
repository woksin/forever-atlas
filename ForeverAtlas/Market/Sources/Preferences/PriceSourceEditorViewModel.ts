// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetPriceSourcePreference } from './Preferences';

/** One ranked source in the draft order, with its maximum age in hours while it is being edited. */
export interface DraftRule { providerId: string; hours: number | null }

/** Saves, or resets to the default, a workspace's price-source order and keeps the outcome. */
@injectable()
export class PriceSourceEditorViewModel {
    readonly feedback: CommandFeedback = idleFeedback();

    get busy() {
        return this.feedback.busy;
    }

    save(command: SetPriceSourcePreference, workspaceId: Guid, sources: readonly DraftRule[], useDefault: boolean, fallback: string) {
        return performCommand(this.feedback, () => {
            command.workspaceId = workspaceId;
            command.useDefault = useDefault;
            command.sources = useDefault ? [] : sources.map(rule => ({ providerId: rule.providerId, maxAgeHours: Number(rule.hours) }));
            return command.execute();
        }, fallback);
    }
}
