// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The part of a command result the feedback helpers read. */
export interface CommandOutcome {
    isSuccess: boolean;
    validationResults?: readonly { message?: string | null }[] | null;
}

/** Busy, success and refusal state of the command a view model issues; a plain object so the view model can observe it. */
export interface CommandFeedback {
    busy: boolean;
    succeeded: boolean;
    errors: string[];
}

export const idleFeedback = (): CommandFeedback => ({ busy: false, succeeded: false, errors: [] });

/** The server's refusal messages for a command that did not succeed, or the one fallback sentence when it gave none. */
export const refusalMessages = (outcome: Pick<CommandOutcome, 'validationResults'>, fallback: string): string[] => {
    const messages = (outcome.validationResults ?? []).map(result => result.message).filter((message): message is string => !!message);
    return messages.length > 0 ? messages : [fallback];
};

/** Runs one command execution, keeping the server's refusal messages (or the fallback sentence); returns whether it succeeded. */
export const performCommand = async (feedback: CommandFeedback, execute: () => Promise<CommandOutcome>, fallback: string): Promise<boolean> => {
    feedback.busy = true;
    feedback.succeeded = false;
    feedback.errors = [];
    try {
        const outcome = await execute();
        if (outcome.isSuccess) {
            feedback.succeeded = true;
            return true;
        }
        feedback.errors = refusalMessages(outcome, fallback);
        return false;
    } catch {
        feedback.errors = [fallback];
        return false;
    } finally {
        feedback.busy = false;
    }
};
