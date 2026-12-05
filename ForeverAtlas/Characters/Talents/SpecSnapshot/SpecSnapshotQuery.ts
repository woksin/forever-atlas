// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy until SpecSnapshot.ts is generated.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { ExportedSpecSnapshot } from '../../../Accounts/Import/SpecSnapshotExportFields';

export class CharacterSpecSnapshot {
    @field(Guid)
    id!: Guid;
    @field(Guid)
    workspaceId!: Guid;
    @field(ExportedSpecSnapshot)
    snapshot!: ExportedSpecSnapshot;
}

interface SpecSnapshotForCharacterParameters {
    workspaceId: Guid;
    characterId: Guid;
}

export class SpecSnapshotForCharacter extends ObservableQueryFor<CharacterSpecSnapshot[], SpecSnapshotForCharacterParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Characters', 'Talents', 'SpecSnapshot');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Talents.SpecSnapshot.CharacterSpecSnapshot', 'Characters', 'Talents', 'SpecSnapshot');
    readonly route = '/api/characters/talents/spec-snapshot/spec-snapshot-for-character';
    readonly queryName = 'ForeverAtlas.Characters.Talents.SpecSnapshot.CharacterSpecSnapshot.SpecSnapshotForCharacter';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: CharacterSpecSnapshot[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('characterId', Guid, false)];

    workspaceId!: Guid;
    characterId!: Guid;

    constructor() {
        super(CharacterSpecSnapshot, true);
    }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'characterId']; }

    static use(args: SpecSnapshotForCharacterParameters, sorting?: Sorting): [QueryResultWithState<CharacterSpecSnapshot[]>, SetSorting] {
        return useObservableQuery<CharacterSpecSnapshot[], SpecSnapshotForCharacter, SpecSnapshotForCharacterParameters>(SpecSnapshotForCharacter, args, sorting);
    }
}
