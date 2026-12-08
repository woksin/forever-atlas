// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';

/** The identity review panel: one change at a time (link, dismiss, unlink, archive, restore) and whether the last one failed. */
export class IdentityReviewViewModel {
    busy = false;
    failed = false;

    /** Resolves with whether the command succeeded. */
    async run(command: { execute: () => Promise<{ isSuccess: boolean }> }, workspaceId: Guid, values: Record<string, unknown>) {
        this.busy = true;
        this.failed = false;
        Object.assign(command, { workspaceId, ...values });
        try {
            const succeeded = (await command.execute()).isSuccess;
            this.failed = !succeeded;
            return succeeded;
        } catch {
            this.failed = true;
            return false;
        } finally {
            this.busy = false;
        }
    }
}
