// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { farmingText } from './farmingText';
import type { CharacterRole } from '../Characters/Roster/Roles/CharacterRole';
import { CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';

export interface CharacterOption {
    id: string;
    name: string;
    class?: string;
    level?: number;
    roles?: readonly CharacterRole[];
}

export interface CharacterNames {
    options: CharacterOption[];
    nameOf: (id: { toString(): string } | undefined | null) => string;
}

/** Characters of the workspace for pickers and labels. An entry without a character reads "Account". */
export const useCharacterNames = (workspaceId?: string): CharacterNames => {
    const { common } = useTranslation(farmingText);
    const [result] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: workspaceId as never } : undefined);
    return useMemo(() => {
        const options = result.data.map(character => ({
            id: character.id.toString(), name: character.name.toString(), class: character.class?.trim(), roles: character.roles ?? undefined,
            level: character.level ?? undefined,
        }));
        const names = new Map(options.map(option => [option.id, option.name]));
        return {
            options,
            nameOf: id => id ? names.get(id.toString()) ?? common.unknownCharacter : common.account,
        };
    }, [result.data, common]);
};
