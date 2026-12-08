// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type CommandOutcome, refusalMessages } from '../Design/Commands/commandFeedback.ts';

/** The busy and refused state a view model keeps for the command it is running. */
export interface RunState {
    busy: boolean;
    error: string | undefined;
}

/** Like `RunState`, for screens that show each refusal message on its own. */
export interface MessageRunState {
    busy: boolean;
    errors: string[];
}

const settle = async (state: { busy: boolean }, execute: () => Promise<CommandOutcome>, refused: (messages: string[]) => void, failure: string) => {
    state.busy = true;
    refused([]);
    try {
        const outcome = await execute();
        if (!outcome.isSuccess) refused(refusalMessages(outcome, failure));
        return outcome.isSuccess;
    } catch {
        refused([failure]);
        return false;
    } finally {
        state.busy = false;
    }
};

/**
 * Runs one command execution against a view model's state: busy while it runs, the joined refusal text kept on
 * failure and cleared otherwise. A thrown execution counts as a refusal. Returns whether the command succeeded.
 */
export const trackCommand = (state: RunState, execute: () => Promise<CommandOutcome>, failure: string) =>
    settle(state, execute, messages => { state.error = messages.join(' ') || undefined; }, failure);

/** Like `trackCommand`, keeping each refusal message separately. */
export const trackCommandMessages = (state: MessageRunState, execute: () => Promise<CommandOutcome>, failure: string) =>
    settle(state, execute, messages => { state.errors = messages; }, failure);
