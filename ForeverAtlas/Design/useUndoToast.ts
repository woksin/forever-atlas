// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback } from 'react';
import { toast } from '@cratis/components/Notifications';

/** What a toast with an "Undo" action says and does. */
export interface UndoOffer {
    /** What was done, e.g. "Goal archived". */
    message: string;
    /** The action's label, e.g. "Undo". */
    actionLabel: string;
    /**
     * Runs the undo. Resolves with the refusal text to show instead, or `undefined` when it went through
     * (the toast is then dismissed). A rejection counts as `failedMessage`.
     */
    undo: () => Promise<string | undefined>;
    /** Shown when the undo throws. */
    failedMessage: string;
    /** Shown once the undo went through, when given. */
    undoneMessage?: string;
    /** Milliseconds before the toast goes away. The Components toaster never shows one for less than 5 seconds. */
    durationMs?: number;
    /** Called when the toast goes away without the undo having been used. */
    onClosed?: () => void;
}

/**
 * Offers an undo as a Components toast. `offer` shows it and returns its id; `dismiss` takes it down. A refusal
 * replaces the toast's text with the refusal and drops the action, so a refused undo cannot be pressed twice.
 */
export const useUndoToast = () => {
    const dismiss = useCallback((id?: string | number) => toast.dismiss(id), []);

    const offer = useCallback((request: UndoOffer) => {
        let busy = false;
        let undone = false;
        const id = toast({
            id: `undo-${Date.now()}-${Math.random().toString(36).slice(2)}`,
            title: request.message,
            duration: request.durationMs ?? 10000,
            onDismiss: () => { if (!undone) request.onClosed?.(); },
            action: {
                children: request.actionLabel,
                onClick: () => {
                    if (busy) return;
                    busy = true;
                    void request.undo().then(
                        refusal => {
                            if (refusal) {
                                toast.update(id, { title: refusal, action: undefined, severity: 'warn' });
                                return;
                            }
                            undone = true;
                            if (request.undoneMessage) toast.update(id, { title: request.undoneMessage, action: undefined, severity: 'success' });
                            else toast.dismiss(id);
                        },
                        () => toast.update(id, { title: request.failedMessage, action: undefined, severity: 'error' }));
                },
            },
        });
        return id;
    }, []);

    return { offer, dismiss };
};
