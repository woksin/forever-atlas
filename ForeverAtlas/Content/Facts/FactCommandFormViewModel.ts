// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Executable {
    execute(): Promise<{ isSuccess: boolean; validationResults: { message: string }[] }>;
}

/** Owns the refusal and accepted feedback of one fact form; the command form owns the values. */
export class FactCommandFormViewModel {
    error: string | undefined = undefined;
    accepted = false;

    /** Executes the form's command; a refusal keeps the first message, a failure the fallback. Returns whether it was accepted. */
    async submit(command: Executable, failure: string) {
        this.accepted = false;
        try {
            const result = await command.execute();
            if (!result.isSuccess) {
                this.error = result.validationResults[0]?.message ?? failure;
                return false;
            }
            this.error = undefined;
            this.accepted = true;
            return true;
        } catch {
            this.error = failure;
            return false;
        }
    }
}
