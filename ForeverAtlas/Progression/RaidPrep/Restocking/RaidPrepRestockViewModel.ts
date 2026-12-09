// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Outcome {
    isSuccess: boolean;
    validationResults?: readonly { message?: string }[];
}

interface Command { execute(): Promise<Outcome> }

/** Tracks adding one assignment's missing items to restock: busy, the refusal text (or the fallback), and success. */
export class RaidPrepRestockViewModel {
    busy = false;
    error?: string;
    saved = false;

    async add(command: Command, failure: string) {
        if (this.busy) return false;
        this.busy = true;
        this.saved = false;
        this.error = undefined;
        try {
            const outcome = await command.execute();
            if (!outcome.isSuccess) {
                this.error = outcome.validationResults?.map(result => result.message).filter(Boolean).join(' ') || failure;
            }
            this.saved = outcome.isSuccess;
            return outcome.isSuccess;
        } catch {
            this.error = failure;
            return false;
        } finally {
            this.busy = false;
        }
    }
}
