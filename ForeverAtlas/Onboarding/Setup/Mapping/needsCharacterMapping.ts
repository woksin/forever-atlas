// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';

export const isMissingContext = (value?: string) => value == null || value === '' || value === 'Unknown';
export const characterFactions = ['Alliance', 'Horde'];

export const needsCharacterMapping = (character: CharacterDirectoryEntry): boolean =>
    !character.isDemo && (isMissingContext(character.region) || isMissingContext(character.ruleset) || !characterFactions.includes(character.faction ?? ''));
