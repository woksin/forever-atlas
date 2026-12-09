// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { trackCommand } from '../commandRun';
import type { PlaceWeekBlock } from '../WeekPlan/Placing/Placing';

/** One block of the goal schedule to place on the week, with the values the command takes. */
export interface ProposedPlacement {
    characterId?: string;
    kind: string;
    title: string;
    day: string;
    startMinute: number;
    minutes: number;
    source: string;
    sourceId: string;
}

/** Owns the busy and refused state of placing proposed goal-schedule blocks on the week. */
export class GoalSchedulePanelViewModel {
    busy = false;
    error: string | undefined = undefined;

    /** Places the blocks in order and stops at the first one the server refuses. */
    place(command: PlaceWeekBlock, workspaceId: Guid, placements: readonly ProposedPlacement[], failure: string) {
        return trackCommand(this, async () => {
            let outcome: Awaited<ReturnType<typeof command.execute>> | undefined;
            for (const placement of placements) {
                command.workspaceId = workspaceId as never;
                command.characterId = (placement.characterId ? Guid.parse(placement.characterId) : undefined) as never;
                command.kind = placement.kind as never;
                command.title = placement.title;
                command.day = placement.day;
                command.startMinute = placement.startMinute;
                command.minutes = placement.minutes;
                command.source = placement.source;
                command.sourceId = Guid.parse(placement.sourceId) as never;
                outcome = await command.execute();
                if (!outcome.isSuccess) break;
            }
            return outcome!;
        }, failure);
    }
}
