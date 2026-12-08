// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { trackCommand } from '../commandRun';
import type { MoveWeekBlock } from '../WeekPlan/Moving/Moving';
import type { RemoveWeekBlock } from '../WeekPlan/Removing/Removing';

/** Owns the busy and refused state of moving or removing one planned block. */
export class PlannedBlockRowViewModel {
    busy = false;
    error: string | undefined = undefined;

    move(command: MoveWeekBlock, blockId: string, day: string, startMinute: number, minutes: number, failure: string) {
        return trackCommand(this, () => {
            command.weekBlockId = Guid.parse(blockId) as never;
            command.day = day;
            command.startMinute = startMinute;
            command.minutes = minutes;
            return command.execute();
        }, failure);
    }

    remove(command: RemoveWeekBlock, blockId: string, failure: string) {
        return trackCommand(this, () => {
            command.weekBlockId = Guid.parse(blockId) as never;
            return command.execute();
        }, failure);
    }
}
