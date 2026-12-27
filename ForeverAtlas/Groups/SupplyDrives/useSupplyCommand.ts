// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { refusalMessages, type CommandOutcome } from '../../Design/Commands/commandFeedback';
import type { SubmissionId } from './useSubmissionId';
import { supplyDriveText } from './supplyDriveText';

type SupplyOutcome = CommandOutcome & { hasExceptions?: boolean };

/** Runs one command at a time, keeps the refusal to show, and rereads the page after success. */
export const useSupplyCommand = (refresh: () => Promise<unknown>, failed?: string) => {
    const text = useTranslation(supplyDriveText);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState('');
    const run = async (execute: () => Promise<SupplyOutcome>, submission?: SubmissionId): Promise<boolean> => {
        setBusy(true);
        setError('');
        try {
            const outcome = await execute();
            if (outcome.isSuccess) {
                submission?.succeeded();
                await refresh();
                return true;
            }
            // Only a validation refusal says for certain that nothing was recorded.
            if (!outcome.hasExceptions && (outcome.validationResults?.length ?? 0) > 0) submission?.refused();
            setError(refusalMessages(outcome, failed ?? text.failed).join(' '));
        } catch {
            setError(failed ?? text.failed);
        } finally {
            setBusy(false);
        }
        return false;
    };
    return { busy, error, run };
};
