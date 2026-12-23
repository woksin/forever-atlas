// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { EquippedItem as EquippedSlot } from '../../../Accounts/Import/AccountExport';

interface SlotDurability {
    slot: number;
    percent: number;
}

export const observedDurability = (slots: readonly EquippedSlot[]): SlotDurability[] =>
    slots.flatMap(({ slot, durabilityCurrent, durabilityMaximum }) =>
        durabilityCurrent != null && durabilityMaximum != null && durabilityMaximum > 0
            ? [{ slot, percent: durabilityCurrent * 100 / durabilityMaximum }]
            : []);

export const lowestDurability = (durability: readonly SlotDurability[]): number | undefined =>
    durability.reduce<number | undefined>((lowest, { percent }) => lowest === undefined ? percent : Math.min(lowest, percent), undefined);

export const formatDurability = (percent: number, locale: string | undefined): string =>
    `${percent.toLocaleString(locale, { maximumFractionDigits: 2 })}%`;
