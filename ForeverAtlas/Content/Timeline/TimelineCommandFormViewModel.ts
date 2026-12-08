// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Executable {
    execute(): Promise<{ isSuccess: boolean; validationResults: { message: string }[] }>;
}

/** Owns the refusal and saved feedback of one timeline form; the command form owns the values. */
export class TimelineCommandFormViewModel {
    error: string | undefined = undefined;
    saved = false;

    /** Executes the form's command; a refusal keeps the first message, a failure the fallback. Returns whether it was accepted. */
    async submit(command: Executable, failure: string) {
        this.saved = false;
        try {
            const result = await command.execute();
            this.error = result.isSuccess ? undefined : (result.validationResults[0]?.message ?? failure);
        } catch {
            this.error = failure;
        }
        this.saved = this.error === undefined;
        return this.saved;
    }
}
