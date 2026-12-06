// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';

const read = (key: string): string | undefined => {
    try {
        const raw = localStorage.getItem(key);
        if (!raw) return undefined;
        const date = new Date(raw);
        return Number.isFinite(+date) && +date >= 0 && date.toISOString() === raw ? raw : undefined;
    } catch {
        return undefined;
    }
};

/** The caller keys its component by workspace, not market or tab. Keep the original window for this opening. */
export const useMarketVisit = (workspaceId: string) => {
    const key = `forever-atlas.market.last-open.${workspaceId}`;
    const [visit] = useState(() => {
        const current = new Date().toISOString();
        const previous = read(key);
        return { current, previous: previous && previous < current ? previous : undefined };
    });
    useEffect(() => {
        const stored = read(key);
        try {
            if (!stored || stored < visit.current) localStorage.setItem(key, visit.current);
        } catch {
            // Storage can be blocked or full; there may be no earlier opening to compare next time.
        }
    }, [key, visit.current]);
    return visit;
};
