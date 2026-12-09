// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface CommandOutcome {
    isSuccess: boolean;
    validationResults?: readonly { message?: string }[];
    exceptionMessages?: readonly string[];
}

/** What a run reports when the command is refused or never reaches the server. */
export interface CommandRunMessages {
    notAccepted: string;
    sendFailed: string;
}

/** Owns the outcome of the commands one Progression screen sends: whether one is running and why the last was refused. */
export class CommandRunViewModel {
    error: string | undefined = undefined;
    busy = false;

    /** Runs a command, keeps the refusal text for display and calls `after` when it was accepted. */
    async run(command: { execute: () => Promise<CommandOutcome> }, messages: CommandRunMessages, after?: () => void) {
        this.busy = true;
        this.error = undefined;
        try {
            const result = await command.execute();
            if (result.isSuccess) {
                after?.();
                return true;
            }
            const refusals = [...(result.validationResults ?? []).map(v => v.message), ...(result.exceptionMessages ?? [])].filter(Boolean);
            this.error = refusals.length > 0 ? refusals.join(' ') : messages.notAccepted;
        } catch {
            this.error = messages.sendFailed;
        } finally {
            this.busy = false;
        }
        return false;
    }
}
