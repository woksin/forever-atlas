// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ItemEvidence } from './ItemEvidence';

export const buildWorklist = (evidence: readonly ItemEvidence[], catalog: readonly { observation: { itemId: number; name?: string } }[]) => {
    const named = new Set(catalog.filter(({ observation }) => observation.name?.trim()).map(({ observation }) => observation.itemId));
    const grouped = new Map<number, Map<string, ItemEvidence>>();
    for (const row of evidence) {
        if (row.itemId <= 0 || named.has(row.itemId)) continue;
        let locations = grouped.get(row.itemId);
        if (!locations) {
            locations = new Map();
            grouped.set(row.itemId, locations);
        }
        const key = JSON.stringify([row.characterId, row.location]);
        const previous = locations.get(key);
        locations.set(key, { ...row, count: (previous?.count ?? 0) + row.count });
    }
    return [...grouped].map(([itemId, byLocation]) => {
        const locations = [...byLocation.values()];
        return { itemId, locations, count: locations.reduce((total, row) => total + row.count, 0) };
    }).sort((left, right) => right.count - left.count || left.itemId - right.itemId);
};

export const formatWorklistIds = (rows: readonly Pick<ItemEvidence, 'itemId'>[]) => rows.map(row => row.itemId).join('\n');
