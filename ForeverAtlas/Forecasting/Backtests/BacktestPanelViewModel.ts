// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Executable {
    execute(): Promise<{ isSuccess: boolean; validationResults: { message: string }[] }>;
}

/** Owns the request and cancel progress and refusals of the backtest panel; the form values stay in the view. */
export class BacktestPanelViewModel {
    busy = false;
    error: string | undefined = undefined;
    cancelling = false;
    cancelError = false;

    async request(command: Executable, fallback: string) {
        this.busy = true;
        this.error = await this.refusalOf(command, fallback);
        this.busy = false;
    }

    async cancel(command: Executable, fallback: string) {
        if (this.cancelling) return;
        this.cancelling = true;
        this.cancelError = !!await this.refusalOf(command, fallback);
        this.cancelling = false;
    }

    private async refusalOf(command: Executable, fallback: string) {
        try {
            const result = await command.execute();
            return result.isSuccess ? undefined : (result.validationResults[0]?.message ?? fallback);
        } catch {
            return fallback;
        }
    }
}
