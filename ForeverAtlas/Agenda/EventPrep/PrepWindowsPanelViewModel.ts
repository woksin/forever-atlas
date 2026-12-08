// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { SetCommandValues } from '@cratis/arc.react/commands';
import { trackCommandMessages } from '../commandRun';
import type { IRemovePrepWindow, RemovePrepWindow } from './Removing/Removing';

/** Owns the busy and refused state of removing a prep window. */
export class PrepWindowsPanelViewModel {
    busy = false;
    errors: string[] = [];

    remove(command: RemovePrepWindow, setCommand: SetCommandValues<IRemovePrepWindow>, workspaceId: Guid, windowId: Guid, failure: string) {
        return trackCommandMessages(this, () => {
            setCommand({ workspaceId, windowId });
            return command.execute();
        }, failure);
    }
}
