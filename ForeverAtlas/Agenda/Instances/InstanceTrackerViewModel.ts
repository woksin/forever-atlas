// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { trackCommand } from '../commandRun';
import type { SetInstanceEntryCap } from './Capping/Capping';
import type { SetInstanceEntryDailyCap } from './DailyCapping/DailyCapping';
import type { LogInstanceEntry } from './Logging/Logging';

/** Owns the busy and refused state of logging an instance entry and setting the player's entry limits. */
export class InstanceTrackerViewModel {
    busy = false;
    error: string | undefined = undefined;

    log(command: LogInstanceEntry, workspaceId: string, characterId: string, instance: string, enteredAt: Date, failure: string) {
        return trackCommand(this, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = Guid.parse(characterId) as never;
            command.instance = instance.trim();
            command.enteredAt = enteredAt;
            return command.execute();
        }, failure);
    }

    setHourlyCap(command: SetInstanceEntryCap, workspaceId: string, entriesPerHour: number, failure: string) {
        return trackCommand(this, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.entriesPerHour = entriesPerHour;
            return command.execute();
        }, failure);
    }

    setDailyCap(command: SetInstanceEntryDailyCap, workspaceId: string, entriesPerDay: number, failure: string) {
        return trackCommand(this, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.entriesPerDay = entriesPerDay;
            return command.execute();
        }, failure);
    }
}
