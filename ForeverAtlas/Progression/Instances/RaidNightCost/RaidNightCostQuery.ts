// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy until the generated slice can be verified.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class RaidNightRange {
    @field(Number) lowCopper!: number;
    @field(Number) highCopper!: number;
}

class RaidNightAttendance {
    @field(String) name?: string;
    @field(Number) instanceId?: number;
    @field(Date) enteredAt!: Date;
}

export class RaidNightItem {
    @field(Number) itemId!: number;
    @field(Number) quantity!: number;
    @field(RaidNightRange) value?: RaidNightRange;
    @field(String) priceSource?: string;
    @field(Date) pricedAt?: Date;
}

export class RaidNightCostReading {
    @field(Guid) characterId!: Guid;
    @field(String) characterName!: string;
    @field(String) date!: string;
    @field(RaidNightAttendance, true) attendance!: RaidNightAttendance[];
    @field(String) market?: string;
    @field(RaidNightItem, true) consumables!: RaidNightItem[];
    @field(RaidNightRange) consumableValue?: RaidNightRange;
    @field(RaidNightRange) repairSpend?: RaidNightRange;
    @field(Date) lastRepairAt?: Date;
    @field(RaidNightRange) repairQuote?: RaidNightRange;
    @field(Date) repairQuotedAt?: Date;
    @field(RaidNightRange) gdkpPaid?: RaidNightRange;
    @field(RaidNightItem, true) loot!: RaidNightItem[];
    @field(RaidNightRange) lootVendorValue?: RaidNightRange;
    @field(RaidNightRange) lootCoin?: RaidNightRange;
    @field(Date) lastLootCoinAt?: Date;
    @field(RaidNightRange) knownCostLessLoot?: RaidNightRange;
}

interface WorkspaceParameters {
    workspaceId: Guid;
    timeZoneId: string;
}

export class RaidNightCostsInWorkspace extends ObservableQueryFor<RaidNightCostReading[], WorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Progression', 'Instances', 'RaidNightCost');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Instances.RaidNightCost.RaidNightCostReading', 'Progression', 'Instances', 'RaidNightCost');
    readonly route = '/api/progression/instances/raid-night-cost/raid-night-costs-in-workspace';
    readonly queryName = 'ForeverAtlas.Progression.Instances.RaidNightCost.RaidNightCostReading.RaidNightCostsInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: RaidNightCostReading[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('timeZoneId', String, false)];

    workspaceId!: Guid;
    timeZoneId!: string;

    constructor() {
        super(RaidNightCostReading, true);
    }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'timeZoneId']; }

    static use(args: WorkspaceParameters, sorting?: Sorting): [QueryResultWithState<RaidNightCostReading[]>, SetSorting] {
        return useObservableQuery<RaidNightCostReading[], RaidNightCostsInWorkspace, WorkspaceParameters>(RaidNightCostsInWorkspace, args, sorting);
    }
}
