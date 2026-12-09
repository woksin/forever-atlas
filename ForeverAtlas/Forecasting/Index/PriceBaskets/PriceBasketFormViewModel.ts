// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Executable {
    execute(): Promise<{ isSuccess: boolean; validationResults: { message: string }[] }>;
}

/** Owns the save progress and refusal of the basket form; the form values stay in the view. */
export class PriceBasketFormViewModel {
    busy = false;
    error: string | undefined = undefined;

    /** Executes the save; a refusal keeps its first message, a failure the fallback. Returns whether it was accepted. */
    async save(command: Executable, fallback: string) {
        this.busy = true;
        try {
            const result = await command.execute();
            this.error = result.isSuccess ? undefined : (result.validationResults[0]?.message ?? fallback);
        } catch {
            this.error = fallback;
        }
        this.busy = false;
        return this.error === undefined;
    }
}
