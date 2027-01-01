// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const agendaSections = [
    { key: 'upNext', path: '/agenda' },
    { key: 'week', path: '/agenda/week' },
    { key: 'lockouts', path: '/agenda/lockouts' },
    { key: 'events', path: '/agenda/events' },
    { key: 'repeatables', path: '/agenda/repeatables' },
    { key: 'beReady', path: '/agenda/be-ready' },
    { key: 'oneMoreRun', path: '/agenda/one-more-run' },
] as const;

export type AgendaSectionKey = typeof agendaSections[number]['key'];

/** The section that now holds an anchor which used to be on `/agenda`; undefined when the anchor did not move. */
export const movedAnchorPath = (hash: string): string | undefined => {
    switch (hash) {
        case '#event-prep':
        case '#pvp-weekly':
            return '/agenda/events';
        case '#realm-clock':
            return '/agenda/lockouts';
        default:
            return undefined;
    }
};

/** The query a section link keeps: the workspace and the character, nothing else. */
export const sectionSearch = (current: URLSearchParams): string => {
    const kept = new URLSearchParams();
    for (const name of ['workspace', 'character']) {
        const value = current.get(name);
        if (value) kept.set(name, value);
    }
    return kept.size ? `?${kept}` : '';
};
