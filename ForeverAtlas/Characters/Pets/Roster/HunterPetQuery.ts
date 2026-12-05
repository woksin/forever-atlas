// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy until the generated slice can be verified.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class ObservedHunterPet {
    @field(String) name!: string;
    @field(String) family?: string;
    @field(Number) level?: number;
    @field(String) loyalty?: string;
    @field(Number) happiness?: number;
}

class ActiveHunterPet {
    @field(Date) at!: Date;
    @field(ObservedHunterPet) pet!: ObservedHunterPet;
}

class StableHunterPets {
    @field(Date) at!: Date;
    @field(ObservedHunterPet, true) pets!: ObservedHunterPet[];
}

export class ExportedHunterPets {
    @field(Number) version!: number;
    @field(Date) observedAt!: Date;
    @field(ActiveHunterPet) active?: ActiveHunterPet;
    @field(StableHunterPets) stable?: StableHunterPets;
}

export class HunterPetRoster {
    @field(Guid) characterId!: Guid;
    @field(String) characterName!: string;
    @field(ExportedHunterPets) pets!: ExportedHunterPets;
}

interface WorkspaceParameters {
    workspaceId: Guid;
}

export class HunterPetsInWorkspace extends ObservableQueryFor<HunterPetRoster[], WorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Characters', 'Pets', 'Roster');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Pets.Roster.HunterPetRoster', 'Characters', 'Pets', 'Roster');
    readonly route = '/api/characters/pets/roster/hunter-pets-in-workspace';
    readonly queryName = 'ForeverAtlas.Characters.Pets.Roster.HunterPetRoster.HunterPetsInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: HunterPetRoster[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() {
        super(HunterPetRoster, true);
    }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: WorkspaceParameters, sorting?: Sorting): [QueryResultWithState<HunterPetRoster[]>, SetSorting] {
        return useObservableQuery<HunterPetRoster[], HunterPetsInWorkspace, WorkspaceParameters>(HunterPetsInWorkspace, args, sorting);
    }
}
