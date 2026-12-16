// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { FarmLootView } from '../Farming/Sessions/Journal/Journal';
import type { DatedStorageCapacity } from '../Inventory/Storage/Capacity';

const generalFreeSlots = (containers: DatedStorageCapacity['slots']['containers']): number | undefined => {
    // Require all five ordinary container readings; the keyring can be missing independently.
    const bags = containers.filter(row => row.id >= 0 && row.id <= 4);
    if (bags.length !== 5) return undefined;

    let free = 0;
    for (const row of bags) {
        if (row.slots === 0 || row.freeSlots === 0) continue;
        const family = row.bagFamily ?? (row.id === 0 || row.bagSubclass === 0 ? 0 : undefined);
        if (family === undefined && (row.bagSubclass ?? 0) <= 0) return undefined;
        if (family !== 0) continue;
        if (row.freeSlots == null) return undefined;
        free += row.freeSlots;
    }
    return free;
};

export const forecastBagsFull = (
    bags: DatedStorageCapacity | undefined,
    loot: readonly Pick<FarmLootView, 'itemId' | 'quantity'>[],
    activeSeconds: number,
    now: Date,
): { minutes: number; observedAt: Date } | undefined => {
    if (!bags?.observedAt) return undefined;
    const observedAt = new Date(bags.observedAt);
    if (!(observedAt <= now)) return undefined;

    // Approximate one general slot per distinct item looted over active time; stack limits and merges are unknown.
    const stacks = new Set(loot.filter(row => row.quantity > 0).map(row => row.itemId)).size;
    if (stacks === 0) return undefined;
    const free = generalFreeSlots(bags.slots.containers);
    if (free === 0) return { minutes: 0, observedAt };
    if (free === undefined || activeSeconds <= 0) return undefined;
    return { minutes: Math.ceil(free * activeSeconds / (60 * stacks)), observedAt };
};
