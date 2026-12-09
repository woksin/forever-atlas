// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Executable {
    execute(): Promise<{ isSuccess: boolean }>;
}

/** Tracks the busy and refused state of saving the reflection. */
export class ReflectionPanelViewModel {
    busy = false;
    error: string | undefined = undefined;

    /** Executes the prepared command; any refusal or failure shows the fallback. Returns whether it was accepted. */
    async run(command: Executable, failure: string) {
        this.busy = true;
        this.error = undefined;
        try {
            const accepted = (await command.execute()).isSuccess;
            if (!accepted) this.error = failure;
            return accepted;
        } catch {
            this.error = failure;
            return false;
        } finally {
            this.busy = false;
        }
    }

    clear() {
        this.error = undefined;
    }
}
