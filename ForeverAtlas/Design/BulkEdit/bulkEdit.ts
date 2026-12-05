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

/** One existing single-row command to run. */
export interface BulkStep {
    label: string;
    run: () => Promise<CommandOutcome>;
}

export interface BulkOutcome {
    applied: number;
    total: number;
    /**
     * The correlation ID of every command that went through, in the order they ran; an empty string where a result
     * carried none. This is what names the changes of the step for "Undo all" (ADR 0189).
     */
    correlationIds: string[];
    failedLabel?: string;
    error?: string;
}

/** Runs the steps one after the other and stops at the first refusal, so what was saved is exactly what is reported. */
export const runBulkSteps = async (steps: readonly BulkStep[], failure: string): Promise<BulkOutcome> => {
    const correlationIds: string[] = [];
    for (const step of steps) {
        let error: string | undefined;
        try {
            const outcome = await step.run();
            if (outcome.isSuccess) correlationIds.push(outcome.correlationId?.toString() ?? '');
            else error = outcome.validationResults?.map(result => result.message).filter(Boolean).join(' ') || failure;
        } catch {
            error = failure;
        }
        if (error) return { applied: correlationIds.length, total: steps.length, correlationIds, failedLabel: step.label, error };
    }
    return { applied: correlationIds.length, total: steps.length, correlationIds };
};

export interface BulkSelection {
    keys: ReadonlySet<string>;
    has: (key: string) => boolean;
    toggle: (key: string) => void;
    clear: () => void;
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
    return { keys, has: key => keys.has(key), toggle, clear };
};
