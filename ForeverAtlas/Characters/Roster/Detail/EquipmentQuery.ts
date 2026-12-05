// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy for the equipment query until Detail.ts is regenerated.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import type { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';

export class EquippedSlot {
    @field(Number)
    slot!: number;
    @field(Number)
    itemId!: number;
    @field(Number)
    durabilityCurrent?: number;
    @field(Number)
    durabilityMaximum?: number;
    @field(Number)
    enchantId?: number;
    @field(Number)
    itemLevel?: number;
}

export class EquipmentSection {
    @field(Number)
    completeness!: SectionCompleteness;
    @field(Date)
    observedAt?: Date;
    @field(EquippedSlot, true)
    slots!: EquippedSlot[];
    @field(Number, true)
    emptySlots?: number[];
}

export class RepairQuote {
    @field(Date)
    observedAt!: Date;
    @field(Number)
    copper!: number;
}

export class CharacterEquipment {
    @field(Guid)
    id!: Guid;
    @field(EquipmentSection)
    equipment?: EquipmentSection;
    @field(RepairQuote)
    repairQuote?: RepairQuote;
}

interface EquipmentInWorkspaceParameters {
    workspaceId: Guid;
}

export class EquipmentInWorkspace extends ObservableQueryFor<CharacterEquipment[], EquipmentInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Characters', 'Roster', 'Detail');
    static readonly part = new PartIdentity('ForeverAtlas.Characters.Roster.Detail.CharacterDetail', 'Characters', 'Roster', 'Detail');
    readonly route = '/api/characters/roster/detail/equipment-in-workspace';
    readonly queryName = 'ForeverAtlas.Characters.Roster.Detail.CharacterDetail.EquipmentInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: CharacterEquipment[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() {
        super(CharacterEquipment, true);
    }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: EquipmentInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<CharacterEquipment[]>, SetSorting] {
        return useObservableQuery<CharacterEquipment[], EquipmentInWorkspace, EquipmentInWorkspaceParameters>(EquipmentInWorkspace, args, sorting);
    }
}
