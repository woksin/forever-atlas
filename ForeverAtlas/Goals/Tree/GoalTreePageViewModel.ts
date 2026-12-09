// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Executable {
    execute(): Promise<{ isSuccess: boolean; validationResults?: readonly { message?: string }[] }>;
}

/** Tracks the busy and refused state of the goal tree's completion and archive commands. */
export class GoalTreePageViewModel {
    busy = false;
    error: string | undefined = undefined;

    /** Prepares and executes one command; a refusal keeps the server's messages, a failure the fallback. Returns whether it was accepted. */
    async run(prepare: () => Executable, failure: string) {
        this.busy = true;
        this.error = undefined;
        try {
            const outcome = await prepare().execute();
            if (!outcome.isSuccess) this.error = outcome.validationResults?.map(result => result.message).filter(Boolean).join(' ') || failure;
            return outcome.isSuccess;
        } catch {
            this.error = failure;
            return false;
        } finally {
            this.busy = false;
        }
    }
}
