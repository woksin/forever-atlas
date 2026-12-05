// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy until the generated slice can be verified.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class DisenchantMaterial {
    @field(Number) itemId!: number;
    @field(Number) quantity!: number;
}

export class DisenchantReceipt {
    @field(String) id!: string;
    @field(Number) itemId!: number;
    @field(Date) at!: Date;
    @field(DisenchantMaterial, true) materials!: DisenchantMaterial[];
}

export class ObservedDisenchantYield {
    @field(Guid) characterId!: Guid;
    @field(String) characterName!: string;
    @field(Number) itemId!: number;
    @field(Number) observations!: number;
    @field(Date) lastObservedAt!: Date;
    @field(DisenchantMaterial, true) materials!: DisenchantMaterial[];
}

interface WorkspaceParameters {
    workspaceId: Guid;
}

export class DisenchantYieldsInWorkspace extends ObservableQueryFor<ObservedDisenchantYield[], WorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Enchanting', 'Yields');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Enchanting.Yields.ObservedDisenchantYield', 'Workshop', 'Enchanting', 'Yields');
    readonly route = '/api/workshop/enchanting/yields/disenchant-yields-in-workspace';
    readonly queryName = 'ForeverAtlas.Workshop.Enchanting.Yields.ObservedDisenchantYield.DisenchantYieldsInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: ObservedDisenchantYield[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() {
        super(ObservedDisenchantYield, true);
    }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: WorkspaceParameters, sorting?: Sorting): [QueryResultWithState<ObservedDisenchantYield[]>, SetSorting] {
        return useObservableQuery<ObservedDisenchantYield[], DisenchantYieldsInWorkspace, WorkspaceParameters>(DisenchantYieldsInWorkspace, args, sorting);
    }
}
