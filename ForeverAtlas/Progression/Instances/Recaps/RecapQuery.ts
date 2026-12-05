// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy until the generated slice can be verified.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

class RunLootReceipt {
    @field(Number) itemId!: number;
    @field(Number) quantity!: number;
}

class RunEncounterObservation {
    @field(Number) encounterId!: number;
    @field(String) name!: string;
    @field(String) phase!: 'start' | 'end';
    @field(Date) at!: Date;
}

export class InstanceRecap {
    @field(String) id!: string;
    @field(String) name?: string;
    @field(Date) enteredAt!: Date;
    @field(Date) exitedAt?: Date;
    @field(Number) goldCopper?: number;
    @field(RunLootReceipt, true) loot!: RunLootReceipt[];
    @field(RunEncounterObservation, true) encounters!: RunEncounterObservation[];
}

class RepairQuote {
    @field(Number) copper!: number;
    @field(Date) observedAt!: Date;
}

export class InstanceRecapCard {
    @field(Guid) characterId!: Guid;
    @field(String) characterName!: string;
    @field(InstanceRecap) run!: InstanceRecap;
    @field(Number) observedDeaths?: number;
    @field(RepairQuote) repairQuote?: RepairQuote;
}

interface WorkspaceParameters {
    workspaceId: Guid;
}

export class InstanceRecapsInWorkspace extends ObservableQueryFor<InstanceRecapCard[], WorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Progression', 'Instances', 'Recaps');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Instances.Recaps.InstanceRecapCard', 'Progression', 'Instances', 'Recaps');
    readonly route = '/api/progression/instances/recaps/instance-recaps-in-workspace';
    readonly queryName = 'ForeverAtlas.Progression.Instances.Recaps.InstanceRecapCard.InstanceRecapsInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: InstanceRecapCard[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() {
        super(InstanceRecapCard, true);
    }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: WorkspaceParameters, sorting?: Sorting): [QueryResultWithState<InstanceRecapCard[]>, SetSorting] {
        return useObservableQuery<InstanceRecapCard[], InstanceRecapsInWorkspace, WorkspaceParameters>(InstanceRecapsInWorkspace, args, sorting);
    }
}
