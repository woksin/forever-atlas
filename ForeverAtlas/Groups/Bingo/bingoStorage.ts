// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cardKey, type Square } from './bingoCard.ts';

/** What this browser keeps for one workspace. `own` is the pasted text, so long lines stay editable. */
export interface BingoState {
    word: string;
    name: string;
    own: string;
    onlyOwn: boolean;
    /** Ids of the ticked squares. */
    ticked: readonly string[];
}

export const emptyBingo: BingoState = { word: '', name: '', own: '', onlyOwn: false, ticked: [] };

export const bingoKey = (workspaceId: string) => `forever-atlas.bingo.${workspaceId}`;

const isState = (value: unknown): value is BingoState => {
    if (value === null || typeof value !== 'object') return false;
    const { word, name, own, onlyOwn, ticked } = value as Record<string, unknown>;
    return typeof word === 'string' && typeof name === 'string' && typeof own === 'string' && typeof onlyOwn === 'boolean'
        && Array.isArray(ticked) && ticked.every(id => typeof id === 'string');
};

/** An empty start when nothing usable is stored or storage is unavailable. */
export const readBingo = (workspaceId: string, storage?: Pick<Storage, 'getItem'>): BingoState => {
    try {
        const stored: unknown = JSON.parse((storage ?? localStorage).getItem(bingoKey(workspaceId)) ?? 'null');
        return isState(stored) ? stored : emptyBingo;
    } catch {
        return emptyBingo;
    }
};

export const writeBingo = (workspaceId: string, state: BingoState, storage?: Pick<Storage, 'setItem'>): void => {
    try {
        (storage ?? localStorage).setItem(bingoKey(workspaceId), JSON.stringify(state));
    } catch {
        // The game then lasts only until the page is left.
    }
};

/** Applies a new word, name or list. Ticks are kept only when the card stays the same. */
export const changeBingo = (
    state: BingoState,
    change: Partial<Omit<BingoState, 'ticked'>>,
    listOf: (state: BingoState) => readonly Square[],
): BingoState => {
    const next = { ...state, ...change };
    const keyOf = (value: BingoState) => cardKey(value.word, value.name, listOf(value));
    return keyOf(next) === keyOf(state) ? next : { ...next, ticked: [] };
};

export const toggleTick = (state: BingoState, id: string): BingoState => ({
    ...state,
    ticked: state.ticked.includes(id) ? state.ticked.filter(ticked => ticked !== id) : [...state.ticked, id],
});
