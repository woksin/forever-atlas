// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { MatrixCharacter } from '../../../Professions/Matrix/Overview/Overview';
import type { GatherMateZone } from './Density';

// Labels describe professions, not the names of individual nodes. See the integration's skill-line sources.
const gatheringProfessions = [
    { id: 182, name: 'Herbalism', category: 'Herb Gathering' },
    { id: 186, name: 'Mining', category: 'Mining' },
    { id: 202, name: 'Engineering', category: 'Extract Gas' },
    { id: 356, name: 'Fishing', category: 'Fishing' },
    { id: 393, name: 'Skinning' },
    { id: 794, name: 'Archaeology', category: 'Archaeology' },
];

const professionsOf = (character: MatrixCharacter) => {
    const keys = new Set(character.professions.map(profession => profession.professionKey));
    return gatheringProfessions.filter(({ id, name }) => {
        const key = name.toLowerCase();
        return keys.has(`skill-line:${id}`) || keys.has(`legacy:${key}`) || keys.has(key);
    });
};

const rankZones = (zones: readonly GatherMateZone[], categories: ReadonlySet<string> | undefined) => zones.map(zone => {
    const types = categories ? zone.nodeTypes.filter(node => categories.has(node.category)) : zone.nodeTypes;
    return { zone, types, count: types.reduce((sum, type) => sum + type.count, 0) };
}).filter(row => row.count > 0).sort((left, right) => right.count - left.count || left.zone.mapId - right.zone.mapId);

export class GatherMateRankingViewModel {
    showAll = false;

    setShowAll(checked: boolean): void {
        this.showAll = checked;
    }

    rank(zones: readonly GatherMateZone[], matrixCharacters: readonly MatrixCharacter[]) {
        const characters = matrixCharacters.map(character => ({
            id: character.characterId.toString(), name: character.characterName, professions: professionsOf(character),
        })).filter(character => character.professions.length > 0);
        const categories = new Set(characters.flatMap(character => character.professions.flatMap(profession => profession.category ? [profession.category] : [])));
        const canFilter = categories.size > 0;
        const rows = rankZones(zones, !this.showAll && canFilter ? categories : undefined);
        return { characters, canFilter, rows };
    }
}
