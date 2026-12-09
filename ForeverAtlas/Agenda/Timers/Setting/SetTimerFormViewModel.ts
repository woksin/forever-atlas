// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { trackCommand } from '../../commandRun';
import type { TimerKind } from '../TimerKind';
import type { SetCharacterTimer } from './Setting';

/** Owns the busy and refused state of entering a cooldown or lockout by hand. */
export class SetTimerFormViewModel {
    busy = false;
    error: string | undefined = undefined;

    save(command: SetCharacterTimer, workspaceId: string, characterId: string, kind: TimerKind, label: string,
        sharedGroup: string, readyAt: Date | undefined, failure: string) {
        return trackCommand(this, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = Guid.parse(characterId) as never;
            command.kind = kind;
            command.label = label.trim();
            command.sharedGroup = (sharedGroup.trim() || undefined) as never;
            command.readyAt = readyAt as never;
            return command.execute();
        }, failure);
    }
}
