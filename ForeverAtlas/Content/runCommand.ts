// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface ExecutableCommand {
    execute(): Promise<{ isSuccess: boolean; validationResults: { message: string }[] }>;
}

/** Executes a command and returns the refusal message, or undefined when it was accepted. */
export const runCommand = async (command: ExecutableCommand, fallback: string): Promise<string | undefined> => {
    try {
        const result = await command.execute();
        return result.isSuccess ? undefined : (result.validationResults[0]?.message ?? fallback);
    } catch {
        return fallback;
    }
};
