// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import type { DismissWatchlistAlert } from '../DismissingAlert/DismissingAlert';
import type { WatchlistAlert } from './Listing';

/** Acknowledges or snoozes one triggered alert and remembers whether that failed. */
@injectable()
export class AlertRowViewModel {
    busy = false;
    failed = false;

    async dismiss(command: DismissWatchlistAlert, row: WatchlistAlert, active: boolean, snooze: boolean) {
        if (!active || this.busy || !row.observationKey) return;
        this.busy = true;
        this.failed = false;
        try {
            command.workspaceId = row.workspaceId;
            command.marketKey = row.marketKey;
            command.itemId = row.itemId;
            command.observationKey = row.observationKey;
            command.snooze = snooze;
            const result = await command.execute();
            this.failed = !result.isSuccess;
        } catch {
            this.failed = true;
        } finally {
            this.busy = false;
        }
    }
}
