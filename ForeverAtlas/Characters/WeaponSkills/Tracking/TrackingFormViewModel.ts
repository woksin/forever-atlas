// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { refusalMessages } from '../../../Design/Commands/commandFeedback.ts';
import type { SetTrackedWeaponType } from './Tracking';

type TrackCommand = ReturnType<typeof SetTrackedWeaponType.use>;

/** The tracked weapon type of one character: the unsaved draft and saving it, one save at a time. */
export class TrackingFormViewModel {
    draft: string | undefined = undefined;
    busy = false;
    errors: string[] = [];

    edit(value: string) {
        this.draft = value;
    }

    async save(workspaceId: Guid, characterId: Guid, tracked: string, [command, setValues]: TrackCommand, fallback: string) {
        this.busy = true;
        this.errors = [];
        try {
            setValues({ workspaceId, characterId, weaponType: (this.draft ?? tracked).trim() });
            const outcome = await command.execute();
            if (outcome.isSuccess) this.draft = undefined;
            else this.errors = refusalMessages(outcome, fallback);
        } catch {
            this.errors = [fallback];
        } finally {
            this.busy = false;
        }
    }
}
