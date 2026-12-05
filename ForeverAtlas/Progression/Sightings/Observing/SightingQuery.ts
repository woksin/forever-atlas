// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy until the generated slice can be verified.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class RareSighting {
    @field(String) name!: string;
    @field(String) classification!: "rare" | "rareelite" | "elite" | "worldboss";
    @field(String) zone!: string;
    @field(Date) at!: Date;
}

export class CharacterRareSighting {
    @field(Guid) characterId!: Guid;
    @field(String) characterName!: string;
    @field(RareSighting) sighting!: RareSighting;
}

interface WorkspaceParameters {
    workspaceId: Guid;
}

export class RareSightingsInWorkspace extends ObservableQueryFor<CharacterRareSighting[], WorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Progression', 'Sightings', 'Observing');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Sightings.Observing.CharacterRareSighting', 'Progression', 'Sightings', 'Observing');
    readonly route = '/api/progression/sightings/observing/rare-sightings-in-workspace';
    readonly queryName = 'ForeverAtlas.Progression.Sightings.Observing.CharacterRareSighting.RareSightingsInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: CharacterRareSighting[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() {
        super(CharacterRareSighting, true);
    }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: WorkspaceParameters, sorting?: Sorting): [QueryResultWithState<CharacterRareSighting[]>, SetSorting] {
        return useObservableQuery<CharacterRareSighting[], RareSightingsInWorkspace, WorkspaceParameters>(RareSightingsInWorkspace, args, sorting);
    }
}
