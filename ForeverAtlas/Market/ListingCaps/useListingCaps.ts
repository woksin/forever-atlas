// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { AuctionsInWorkspace } from '../Auctions/Monitoring';
import { countLiveListings, reviewListingCap } from './listingCap';

const validCap = (value: unknown): value is number => typeof value === 'number' && Number.isSafeInteger(value) && value >= 0;

const isRecord = (stored: unknown): stored is Record<string, unknown> =>
    stored !== null && typeof stored === 'object' && !Array.isArray(stored);

const readCaps = (key: string): Map<number, number> => {
    try {
        const stored: unknown = JSON.parse(localStorage.getItem(key) ?? '{}');
        const entries = isRecord(stored) ? Object.entries(stored) : [];
        return new Map(entries.flatMap(([item, cap]) => validCap(cap) ? [[Number(item), cap]] : []));
    } catch {
        return new Map();
    }
};

const saveCaps = (key: string, caps: ReadonlyMap<number, number>) => {
    try {
        if (caps.size === 0) localStorage.removeItem(key);
        else localStorage.setItem(key, JSON.stringify(Object.fromEntries(caps)));
        return true;
    } catch {
        return false;
    }
};

/** The owning view is keyed by workspace. Only configured caps require the live feed. */
export const useListingCaps = (workspaceId: Guid, active = true) => {
    const key = `forever-atlas.listing-caps.${workspaceId}`;
    const [caps, setCaps] = useState(() => readCaps(key));
    const [saveFailed, setSaveFailed] = useState(false);
    const [result] = AuctionsInWorkspace.when(active && caps.size > 0).use({ workspaceId });
    const available = result.isReady && result.isSuccess && result.isAuthorized;
    const counts = useMemo(() => available ? countLiveListings(result.data) : undefined, [available, result.data]);

    const change = (itemId: number, value: number | null) => {
        if (value !== null && !validCap(value)) return;
        const next = new Map(caps);
        if (value === null) next.delete(itemId);
        else next.set(itemId, value);
        setCaps(next);
        setSaveFailed(!saveCaps(key, next));
    };

    return {
        review: (itemId: number) => reviewListingCap(caps.get(itemId), itemId, counts),
        counting: !result.isReady || result.isPerforming,
        change,
        saveFailed,
    };
};
