// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type EntityKind = 'item' | 'character' | 'goal' | 'timer';

export interface EntityRef {
    kind: EntityKind;
    /** Item id as a decimal string, otherwise the entity's Guid. */
    id: string;
    /** Timers only: the owning character, so Agenda can keep its character filter. */
    characterId?: string;
}

export interface EntityDestination {
    label: 'openInventory' | 'openMarket' | 'openCharacter' | 'openAgenda' | 'openGoals';
    /** Path and query string; carries `from` so the owning screen can offer a way back. */
    to: string;
}

/** The filters that mean the same on every screen. Tab, sort and page parameters belong to one screen and are not carried. */
const sharedFilters = ['workspace', 'character', 'market'] as const;

/** Where a card's "Open in" goes. Shared filters in the current URL are kept; `from` is the current page so the owner can link back. */
export const entityDestinations = (entity: EntityRef, current: { pathname: string; search: string }): EntityDestination[] => {
    const here = new URLSearchParams(current.search);
    const build = (path: string, extra: Record<string, string | undefined> = {}) => {
        const next = new URLSearchParams();
        sharedFilters.forEach(name => { const value = here.get(name); if (value) next.set(name, value); });
        Object.entries(extra).forEach(([name, value]) => { if (value) next.set(name, value); });
        next.set('from', `${current.pathname}${current.search}`);
        return `${path}?${next}`;
    };
    switch (entity.kind) {
        case 'item':
            return [
                { label: 'openInventory', to: build('/inventory') },
                { label: 'openMarket', to: build(`/market/items/${entity.id}`) },
            ];
        case 'character':
            return [
                { label: 'openCharacter', to: build(`/characters/${entity.id}`) },
                { label: 'openInventory', to: build('/inventory', { character: entity.id }) },
                { label: 'openAgenda', to: build('/agenda', { character: entity.id }) },
            ];
        case 'goal':
            return [{ label: 'openGoals', to: build('/goals', { goal: entity.id }) }];
        case 'timer':
            return [{ label: 'openAgenda', to: build('/agenda', { character: entity.characterId, timer: entity.id }) }];
    }
};

/** The page `from` names, or undefined. Only same-app absolute paths are accepted. */
export const backTarget = (search: string): string | undefined => {
    const from = new URLSearchParams(search).get('from');
    return from && from.startsWith('/') && !from.startsWith('//') && !from.includes('\\') ? from : undefined;
};
