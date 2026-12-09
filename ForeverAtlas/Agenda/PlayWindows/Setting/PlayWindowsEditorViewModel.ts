// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { trackCommand } from '../../commandRun';
import type { WeeklyWindow } from '../../Week/goalSchedule';
import type { SetPlayWindows } from './Setting';

/** Owns the busy and refused state of saving the player's weekly play windows. */
export class PlayWindowsEditorViewModel {
    busy = false;
    error: string | undefined = undefined;

    save(command: SetPlayWindows, workspaceId: Guid, windows: WeeklyWindow[], failure: string) {
        return trackCommand(this, () => {
            command.workspaceId = workspaceId;
            command.windows = windows;
            return command.execute();
        }, failure);
    }
}
