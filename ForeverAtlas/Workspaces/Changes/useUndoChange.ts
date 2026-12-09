// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { changesText, undoRefusalText } from './changesText';
import { UndoChange } from './Undoing/Undoing';

/** Runs the undo command for one recent change and keeps the refusal text the server gave. */
export const useUndoChange = (workspaceId?: Guid) => {
    const text = useTranslation(changesText);
    const [command] = UndoChange.use();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();

    /** `streamId` is the row's own stream ID; a change on the workspace stream has none (ADR 0202). */
    const undo = async (changeId: number, streamId?: Guid | null): Promise<boolean> => {
        if (!workspaceId || busy) return false;
        setBusy(true);
        setError(undefined);
        try {
            command.workspaceId = workspaceId;
            command.changeId = changeId;
            command.streamId = streamId ?? undefined;
            const outcome = await command.execute();
            if (!outcome.isSuccess) {
                setError(undoRefusalText(outcome.validationResults, text.refusals) || text.undoFailed);
            }
            return outcome.isSuccess;
        } catch {
            setError(text.undoFailed);
            return false;
        } finally {
            setBusy(false);
        }
    };

    /** Runs the undo without touching `busy` or `error`; resolves with the refusal text, or `undefined` when it went through. */
    const attempt = async (changeId: number, streamId?: Guid | null): Promise<string | undefined> => {
        if (!workspaceId) return text.undoFailed;
        try {
            command.workspaceId = workspaceId;
            command.changeId = changeId;
            command.streamId = streamId ?? undefined;
            const outcome = await command.execute();
            return outcome.isSuccess ? undefined : undoRefusalText(outcome.validationResults, text.refusals) || text.undoFailed;
        } catch {
            return text.undoFailed;
        }
    };

    return { busy, error, undo, attempt, clear: useCallback(() => setError(undefined), []) };
};
