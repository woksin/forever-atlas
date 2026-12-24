// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The values of the `tab` query parameter that show the holdings table, each being its location filter. */
export const holdingLocations = ['all', 'bags', 'bank', 'equipped', 'mail', 'auction'] as const;

/** The sections of the Inventory page. The section is derived from `tab`; a section opens on its first view. */
export const inventorySections = [
    { key: 'items', views: ['all', 'explore', 'totals', 'currencies'] },
    { key: 'move', views: ['routing', 'checklist', 'sellDown'] },
    { key: 'restock', views: ['restock', 'vendorRun'] },
    { key: 'sources', views: ['sources', 'unnamed', 'guildBank'] },
] as const;

export type HoldingLocation = typeof holdingLocations[number];
export type InventorySection = typeof inventorySections[number];
export type InventoryViewKey = InventorySection['views'][number];
export type InventoryTab = InventoryViewKey | HoldingLocation;

export const isHoldingLocation = (value: string | null): value is HoldingLocation => holdingLocations.some(location => location === value);

/** The view a tab belongs to: every location is the one holdings view. */
export const viewOf = (tab: InventoryTab): InventoryViewKey => isHoldingLocation(tab) ? 'all' : tab;

export const sectionOf = (tab: InventoryTab): InventorySection => {
    const view = viewOf(tab);
    return inventorySections.find(section => section.views.some(key => key === view)) ?? inventorySections[0];
};

export const inventoryTab = (value: string | null): InventoryTab => isHoldingLocation(value)
    ? value
    : inventorySections.flatMap(section => [...section.views]).find(view => view === value) ?? 'all';

/** The query for another tab, keeping every other parameter. */
export const tabSearch = (current: URLSearchParams, tab: InventoryTab) => {
    const next = new URLSearchParams(current);
    if (tab === 'all') next.delete('tab'); else next.set('tab', tab);
    return next;
};
