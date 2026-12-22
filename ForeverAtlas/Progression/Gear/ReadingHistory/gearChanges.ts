// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { GearVersionItem } from './ReadingHistory';

type GearChange =
    | { kind: 'equip'; slot: number; item: number }
    | { kind: 'remove'; slot: number; item: number }
    | { kind: 'swap'; slot: number; before: number; after: number };

/** Compare two complete readings by slot, ignoring audit metadata about the same item. */
export function gearChanges(previous: readonly GearVersionItem[], current: readonly GearVersionItem[]): GearChange[] {
    const before = new Map(previous.map(item => [item.slot, item.itemId]));
    const after = new Map(current.map(item => [item.slot, item.itemId]));
    const slots = [...new Set([...before.keys(), ...after.keys()])].sort((left, right) => left - right);
    return slots.flatMap<GearChange>(slot => {
        const oldItem = before.get(slot);
        const newItem = after.get(slot);
        if (oldItem === newItem) return [];
        if (oldItem === undefined) return newItem === undefined ? [] : [{ kind: 'equip', slot, item: newItem }];
        if (newItem === undefined) return [{ kind: 'remove', slot, item: oldItem }];
        return [{ kind: 'swap', slot, before: oldItem, after: newItem }];
    });
}
