// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { trackCommand } from '../commandRun';
import type { PlaceWeekBlock } from '../WeekPlan/Placing/Placing';
import type { WeekBlockDraft } from './WeekPlanner';

/** Owns the busy and refused state of placing a block on the week. */
export class WeekPlannerViewModel {
    busy = false;
    error: string | undefined = undefined;

    place(command: PlaceWeekBlock, workspaceId: Guid, draft: WeekBlockDraft, startMinute: number, minutes: number, failure: string) {
        return trackCommand(this, () => {
            command.workspaceId = workspaceId as never;
            command.characterId = (draft.characterId ? Guid.parse(draft.characterId) : undefined) as never;
            command.kind = draft.kind;
            command.title = draft.title.trim();
            command.day = draft.day;
            command.startMinute = startMinute;
            command.minutes = minutes;
            command.source = draft.source;
            command.sourceId = (draft.sourceId ? Guid.parse(draft.sourceId) : undefined) as never;
            return command.execute();
        }, failure);
    }
}
