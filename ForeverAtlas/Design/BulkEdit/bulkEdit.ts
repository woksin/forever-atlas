// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';

/**
 * Most recorded changes one bulk step makes. One Undo reverses at most this many (UndoChanges.MaximumChanges),
 * so a step that records two changes per row takes half as many rows.
 */
export const maxBulkChanges = 25;

/** One selected row as the preview shows it. A row with `skip` is left as it is, and says why. */
export interface BulkPreviewRow {
    key: string;
    label: string;
    before: string;
    after: string;
    skip?: string;
}

interface CommandOutcome {
    isSuccess: boolean;
    validationResults?: { message: string }[];
    correlationId?: { toString(): string };
}

export interface BulkOutcome {
    error?: string;
}

export const applyBulkEdit = async (execute: () => Promise<CommandOutcome>, failure: string, expect: (ids: string[]) => void): Promise<BulkOutcome> => {
    try {
        const result = await execute();
        if (result.isSuccess) {
            if (result.correlationId) expect([result.correlationId.toString()]);
            return {};
        }
        return { error: result.validationResults?.map(entry => entry.message).filter(Boolean).join(' ') || failure };
    } catch {
        return { error: failure };
    }
};

export interface BulkSelection {
    keys: ReadonlySet<string>;
    has: (key: string) => boolean;
    toggle: (key: string) => void;
    clear: () => void;
    select: (keys: readonly string[]) => void;
}

/** The rows ticked on one list screen, by row key. Only rows the player can change get a tick box. */
export const useBulkSelection = (): BulkSelection => {
    const [keys, setKeys] = useState<ReadonlySet<string>>(new Set());
    const toggle = useCallback((key: string) => setKeys(current => {
        const next = new Set(current);
        if (!next.delete(key)) next.add(key);
        return next;
    }), []);
    const clear = useCallback(() => setKeys(new Set()), []);
    const select = useCallback((ids: readonly string[]) => setKeys(new Set(ids)), []);
    return { keys, select, has: key => keys.has(key), toggle, clear };
};
