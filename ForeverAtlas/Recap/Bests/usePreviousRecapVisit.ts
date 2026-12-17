// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';

const readVisit = (key: string): Date | undefined => {
    try {
        const stored = localStorage.getItem(key);
        const date = stored ? new Date(stored) : undefined;
        return date && Number.isFinite(+date) && date.toISOString() === stored ? date : undefined;
    } catch {
        return undefined;
    }
};

/** Capture the previous opening once per workspace page mount; not shared with Today or other devices. */
export const usePreviousRecapVisit = (workspaceId: string) => {
    const key = `forever-atlas.last-recap-visit.${workspaceId}`;
    const [{ previous, current }] = useState(() => ({ previous: readVisit(key), current: new Date() }));
    useEffect(() => {
        const stored = readVisit(key);
        try {
            if (!stored || stored < current) localStorage.setItem(key, current.toISOString());
        } catch {
            // The marker is best-effort when storage is blocked or full.
        }
    }, [key, current]);
    return previous && previous < current ? previous : undefined;
};
