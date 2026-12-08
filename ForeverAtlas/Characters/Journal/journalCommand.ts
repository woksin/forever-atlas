// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { JournalText } from './journalText';

interface JournalOutcome {
    isSuccess: boolean;
    validationResults?: readonly { reasonDetail?: string | null; message?: string | null }[] | null;
}

/** The text a refused or failed journal command is shown with. */
export type JournalMessages = Pick<JournalText, 'failed' | 'invalid' | 'refusals'>;

/** Runs a journal command and turns its outcome into the refusal sentences to show; a failure to run is one fallback sentence. */
export const runJournalCommand = async (execute: () => Promise<JournalOutcome>, messages: JournalMessages) => {
    try {
        const { isSuccess, validationResults } = await execute();
        if (isSuccess) return { succeeded: true, errors: [] as string[] };
        const refusals: Readonly<Record<string, string>> = messages.refusals;
        const errors = (validationResults ?? []).map(({ reasonDetail }) =>
            reasonDetail && Object.prototype.hasOwnProperty.call(refusals, reasonDetail) ? refusals[reasonDetail] : messages.invalid);
        return { succeeded: false, errors: errors.length > 0 ? errors : [messages.failed] };
    } catch {
        return { succeeded: false, errors: [messages.failed] };
    }
};
