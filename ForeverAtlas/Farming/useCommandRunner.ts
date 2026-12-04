// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';

interface Outcome {
    isSuccess: boolean;
    validationResults?: { message: string }[];
}

export interface CommandRunner {
    busy: boolean;
    error?: string;
    /** Runs one command execution; returns whether it succeeded and keeps the refusal text otherwise. */
    run: (execute: () => Promise<Outcome>, failure?: string) => Promise<boolean>;
    clear: () => void;
}

/** Tracks the busy and refused state of commands issued from one form or panel. */
export const useCommandRunner = (): CommandRunner => {
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();

    const run = useCallback(async (execute: () => Promise<Outcome>, failure = 'That could not be saved.') => {
        setBusy(true);
        setError(undefined);
        try {
            const outcome = await execute();
            if (!outcome.isSuccess) setError(outcome.validationResults?.map(result => result.message).filter(Boolean).join(' ') || failure);
            return outcome.isSuccess;
        } catch {
            setError(failure);
            return false;
        } finally {
            setBusy(false);
        }
    }, []);

    return { busy, error, run, clear: useCallback(() => setError(undefined), []) };
};
