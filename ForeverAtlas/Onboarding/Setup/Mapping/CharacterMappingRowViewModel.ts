// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import type { SetCharacterContext } from './Mapping';
import { characterFactions as factions, isMissingContext as isMissing } from './needsCharacterMapping.ts';

type SaveCommand = Pick<SetCharacterContext, 'characterId' | 'workspaceId' | 'region' | 'ruleset' | 'faction' | 'execute'>;

export class CharacterMappingRowViewModel {
    region = '';
    ruleset = '';
    faction = '';
    status: 'idle' | 'saving' | 'failed' | 'saved' = 'idle';

    get canSave() {
        return this.status !== 'saving' && !!(this.region || this.ruleset || this.faction);
    }

    async save(workspace: Guid, character: Pick<CharacterDirectoryEntry, 'id' | 'region' | 'ruleset' | 'faction'>, command: SaveCommand) {
        this.status = 'saving';
        command.characterId = character.id;
        command.workspaceId = workspace;
        const properties = {
            region: isMissing(character.region) && this.region ? this.region : undefined,
            ruleset: isMissing(character.ruleset) && this.ruleset ? this.ruleset : undefined,
            faction: !factions.includes(character.faction ?? '') && this.faction ? this.faction : undefined,
        };
        command.region = properties.region!;
        command.ruleset = properties.ruleset!;
        command.faction = properties.faction!;
        try {
            this.status = (await command.execute()).isSuccess ? 'saved' : 'failed';
            this.region = '';
            this.ruleset = '';
            this.faction = '';
        } catch {
            this.status = 'failed';
        }
    }
}
