// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { copperStepOf, defaultCopperStep } from './relistPrice';

const savedStep = (key: string): string => {
    try {
        return String(copperStepOf(localStorage.getItem(key) ?? '') ?? defaultCopperStep);
    } catch {
        return String(defaultCopperStep);
    }
};

/** The owning view is keyed by workspace. Only valid settings are persisted. */
export const useRelistStep = (workspaceId: string) => {
    const key = `forever-atlas.relist-copper.${workspaceId}`;
    const [draft, setDraft] = useState(() => savedStep(key));
    const [saveFailed, setSaveFailed] = useState(false);

    const changeStep = (value: string) => {
        setDraft(value);
        const copper = copperStepOf(value);
        if (copper === undefined) return;
        try {
            localStorage.setItem(key, String(copper));
            setSaveFailed(false);
        } catch {
            setSaveFailed(true);
        }
    };

    return { draft, step: copperStepOf(draft), changeStep, saveFailed };
};
