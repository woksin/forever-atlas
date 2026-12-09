// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { GenerateSessionPlan } from '../../Sessions/Generate/Generate';

/** Tracks asking for a fresh session plan from the advisor, and what refused it. */
export class TodayAdvisorViewModel {
    readonly generating = idleFeedback();

    get busy() {
        return this.generating.busy;
    }

    async generate(command: GenerateSessionPlan, workspaceId: Guid, marketKey: string, failure: string, onGenerated: () => void) {
        const generated = await performCommand(this.generating, () => {
            command.workspaceId = workspaceId;
            command.marketKey = marketKey;
            return command.execute();
        }, failure);
        if (generated) onGenerated();
    }
}
