// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Outcome {
    isSuccess: boolean;
    validationResults?: readonly { message?: string }[];
}

interface Command { execute(): Promise<Outcome> }

/** Tracks ticking manual checks of one raid-prep checklist: busy and the refusal text (or the fallback). */
export class RaidPrepChecklistViewModel {
    busy = false;
    error?: string;

    async setChecked(command: Command, failure: string) {
        if (this.busy) return false;
        this.busy = true;
        this.error = undefined;
        try {
            const outcome = await command.execute();
            if (!outcome.isSuccess) {
                this.error = outcome.validationResults?.map(result => result.message).filter(Boolean).join(' ') || failure;
            }
            return outcome.isSuccess;
        } catch {
            this.error = failure;
            return false;
        } finally {
            this.busy = false;
        }
    }
}
