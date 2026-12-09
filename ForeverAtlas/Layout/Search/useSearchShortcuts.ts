// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { SearchEntity } from './SearchEntity';
import { readSearchShortcuts, rememberEntity, rememberSearch, shortcutLimit, writeSearchShortcuts } from './searchShortcuts';

/** PaletteSearch is keyed by workspace so no state or selected row follows a workspace switch. */
export const useSearchShortcuts = (workspaceId?: string) => {
    const [state, setState] = useState(() => readSearchShortcuts(workspaceId));
    const [failed, setFailed] = useState(false);
    const update = (change: Parameters<typeof writeSearchShortcuts>[1]) => {
        if (!workspaceId) return;
        try {
            setState(writeSearchShortcuts(workspaceId, change));
            setFailed(false);
        } catch {
            setFailed(true);
        }
    };
    return {
        ...state, failed, pinLimitReached: state.pins.length >= shortcutLimit,
        record: (search?: string, entity?: SearchEntity) => {
            if (!search && !entity) return;
            update(current => {
                const next = search ? rememberSearch(current, search) : current;
                return entity ? { ...next, opened: rememberEntity(next.opened, entity) } : next;
            });
        },
        togglePin: (entity: SearchEntity) => update(current => ({
            ...current,
            pins: current.pins.some(pin => pin.key === entity.key) ? current.pins.filter(pin => pin.key !== entity.key)
                : current.pins.length < shortcutLimit ? rememberEntity(current.pins, entity) : current.pins,
        })),
        clearHistory: () => update(current => ({ ...current, searches: [], opened: [] })),
    };
};
