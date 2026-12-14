// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const guid = /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i;

type Destination = { path: string; params?: Record<string, string>; itemId?: number; hash?: string };

const noteDestination = (kind: string, rest: string[], id: string): Destination | undefined => {
    switch (kind) {
        case 'journal':
            return rest.length === 2 && guid.test(rest[0]) && guid.test(id) ? { path: '/characters/journal', params: { character: rest[0] } } : undefined;
        case 'reminder':
            return rest.length === 1 && guid.test(id) ? { path: '/agenda' } : undefined;
        case 'wanted':
            return rest.length === 2 && guid.test(rest[0]) && /^[1-9][0-9]{0,9}$/.test(id) ? { path: '/market', params: { tab: 'wanted' } } : undefined;
        case 'setup-vault':
            return rest.length === 1 && guid.test(id) ? { path: '/settings', hash: '#addon-setup-vault' } : undefined;
        default: return undefined;
    }
};

/** Rebuild same-app destinations from known key formats. Nothing from storage can supply a path or workspace. */
export const searchEntityDestination = (key: string): Destination | undefined => {
    const [kind, ...rest] = key.split(':');
    const id = rest[rest.length - 1] ?? '';
    switch (kind) {
        case 'item': {
            const itemId = Number(id);
            return rest.length === 1 && /^[1-9][0-9]{0,9}$/.test(id) && itemId <= 2147483647
                ? { path: `/market/items/${id}`, itemId } : undefined;
        }
        case 'character':
            return rest.length === 1 && guid.test(id) ? { path: `/characters/${id}` } : undefined;
        case 'goal':
            if (rest.length !== 2 || !guid.test(id)) return undefined;
            if (rest[0] === 'gold') return { path: '/ledger', params: { goal: id } };
            return rest[0] === 'account' ? { path: '/goals', params: { goal: id } } : undefined;
        case 'place':
            return rest.length === 1 && guid.test(id) ? { path: '/farming/places', params: { note: id } } : undefined;
        case 'encounter':
            return rest.length === 1 && /^[0-9a-f]{64}$/.test(id) ? { path: '/raid-prep', params: { encounter: id } } : undefined;
        case 'recipe':
            return rest.length >= 2 && rest.every(Boolean) ? { path: '/professions' } : undefined;
        case 'quest':
            return rest.length === 1 && /^\d+$/.test(id) ? { path: '/progression', params: { tab: 'quests' } } : undefined;
        case 'reputation':
            return id ? { path: '/progression', params: { tab: 'reputation' } } : undefined;
        case 'timeline':
            return rest.length === 1 && guid.test(id) ? { path: '/content' } : undefined;
        default:
            return noteDestination(kind, rest, id);
    }
};
