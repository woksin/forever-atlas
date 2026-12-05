// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface EquipmentAuditPreferences {
    repairThreshold: number;
    enchantSlots: readonly number[];
}

export const defaultRepairThreshold = 25;

const keyFor = (workspaceId: string) => `forever-atlas:equipment-audit:${workspaceId}`;

const isWholeNumberInRange = (value: unknown, maximum: number): value is number =>
    typeof value === 'number' && Number.isInteger(value) && value >= 0 && value <= maximum;

export const parseRepairThreshold = (input: string): number | undefined =>
    /^\d{1,3}$/.test(input) && isWholeNumberInRange(Number(input), 100) ? Number(input) : undefined;

// The range is the addon's scan bound, not a list of enchantable slots.
export const parseEnchantSlots = (input: string): number[] | undefined => {
    if (!input.trim()) return [];
    const parts = input.split(',').map(part => part.trim());
    const slots = parts.map(Number);
    return parts.every(part => /^\d{1,2}$/.test(part)) && slots.every(slot => isWholeNumberInRange(slot, 30))
        ? [...new Set(slots)].sort((left, right) => left - right)
        : undefined;
};

const defaultPreferences: EquipmentAuditPreferences = { repairThreshold: defaultRepairThreshold, enchantSlots: [] };

export const readEquipmentAuditPreferences = (workspaceId: string): EquipmentAuditPreferences => {
    try {
        const saved: unknown = JSON.parse(localStorage.getItem(keyFor(workspaceId)) ?? 'null');
        if (saved === null || typeof saved !== 'object') return defaultPreferences;
        const threshold = 'repairThreshold' in saved ? saved.repairThreshold : undefined;
        const slots = 'enchantSlots' in saved ? saved.enchantSlots : undefined;
        return {
            repairThreshold: isWholeNumberInRange(threshold, 100) ? threshold : defaultRepairThreshold,
            enchantSlots: Array.isArray(slots) ? slots.filter((slot: unknown) => isWholeNumberInRange(slot, 30)) : [],
        };
    } catch {
        return defaultPreferences;
    }
};

export const saveEquipmentAuditPreferences = (workspaceId: string, preferences: EquipmentAuditPreferences): void => {
    localStorage.setItem(keyFor(workspaceId), JSON.stringify(preferences));
};
