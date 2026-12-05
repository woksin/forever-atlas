// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';

interface Outcome {
    isSuccess: boolean;
    validationResults?: readonly { message?: string }[];
}

export interface CommandRunner {
    busy: boolean;
    succeeded: boolean;
    errors: string[];
    run: (execute: () => Promise<Outcome>) => Promise<boolean>;
}

/** Tracks one command at a time: busy, succeeded, and the server's refusal messages or one fallback sentence. */
export const useCommandRunner = (fallback: string): CommandRunner => {
    const [busy, setBusy] = useState(false);
    const [succeeded, setSucceeded] = useState(false);
    const [errors, setErrors] = useState<string[]>([]);

    const run = useCallback(async (execute: () => Promise<Outcome>) => {
        setBusy(true);
        setSucceeded(false);
        setErrors([]);
        try {
            const outcome = await execute();
            if (outcome.isSuccess) {
                setSucceeded(true);
                return true;
            }
            const messages = (outcome.validationResults ?? []).map(result => result.message).filter((message): message is string => !!message);
            setErrors(messages.length > 0 ? messages : [fallback]);
            return false;
        } catch {
            setErrors([fallback]);
            return false;
        } finally {
            setBusy(false);
        }
    }, [fallback]);

    return { busy, succeeded, errors, run };
};
