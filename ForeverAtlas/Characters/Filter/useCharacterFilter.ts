// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback } from 'react';
import { useSearchParams } from 'react-router-dom';
import { CharacterNames } from '../../Farming/useCharacterNames';

export interface CharacterFilter {
    /** The character id from `?character=`, or undefined when absent or not a character of the workspace. */
    characterId?: string;
    set: (characterId?: string) => void;
}

/** Reads and writes the optional `?character=<id>` URL parameter. An id that matches no loaded character is ignored. */
export const useCharacterFilter = (characters: CharacterNames): CharacterFilter => {
    const [params, setParams] = useSearchParams();
    const requested = params.get('character') ?? undefined;
    const characterId = requested && (characters.options.length === 0 || characters.options.some(option => option.id === requested)) ? requested : undefined;
    const set = useCallback((id?: string) => setParams(previous => {
        const next = new URLSearchParams(previous);
        if (id) next.set('character', id); else next.delete('character');
        return next;
    }), [setParams]);
    return { characterId, set };
};
