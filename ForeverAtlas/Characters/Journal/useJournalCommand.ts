// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { journalText } from './journalText';

interface JournalOutcome {
    isSuccess: boolean;
    validationResults?: readonly { reasonDetail?: string | null; message?: string | null }[] | null;
}

export const useJournalCommand = () => {
    const text = useTranslation(journalText);
    const runner = useCommandRunner(text.failed);
    const refusals: Readonly<Record<string, string>> = text.refusals;
    return { ...runner, run: (execute: () => Promise<JournalOutcome>) => runner.run(async () => {
        const { isSuccess, validationResults } = await execute();
        return { isSuccess, validationResults: validationResults?.map(({ reasonDetail }) => ({
            message: reasonDetail && Object.prototype.hasOwnProperty.call(refusals, reasonDetail) ? refusals[reasonDetail] : text.invalid,
        })) };
    }) };
};
