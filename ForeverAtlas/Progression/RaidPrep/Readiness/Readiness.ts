// Hand-written Arc proxy; replace on the next proxy generation.
import { ConsumableNeedRow } from '../../../Inventory/Restock/Substitutions/needContract';
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { ObservableQueryWhen, SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { ParameterDescriptor, PartIdentity, SliceLocation } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';

export class RaidPrepItem {
    @field(Number)
    itemId!: number;
    @field(String)
    itemName!: string;
    @field(Number)
    requiredQuantity!: number;
    @field(Guid)
    characterId?: Guid;
    @field(String)
    role?: string;
}

export class RaidPrepTemplate {
    @field(Guid)
    id!: Guid;
    @field(String)
    name!: string;
    @field(RaidPrepItem, true)
    items!: RaidPrepItem[];
    @field(String, true)
    manualItems!: string[];
}

export class RaidPrepRequirement {
    @field(Number)
    itemId!: number;
    @field(String)
    itemName!: string;
    @field(Number)
    requiredQuantity!: number;
}

export class RaidPrepAssignment {
    @field(Guid)
    id!: Guid;
    @field(Guid)
    templateId!: Guid;
    @field(String)
    templateName!: string;
    @field(Guid)
    characterId!: Guid;
    @field(Guid)
    raidPlanId?: Guid;
    @field(String)
    role?: string;
    @field(RaidPrepRequirement, true)
    items!: RaidPrepRequirement[];
    @field(String, true)
    manualItems!: string[];
    @field(Number, true)
    checkedItems!: number[];
}

export class RaidPrepHolding {
    @field(String)
    location!: string;
    @field(Number)
    quantity?: number;
    @field(String)
    knowledge!: string;
    @field(Number)
    completeness?: SectionCompleteness;
    @field(Date)
    observedAt?: Date;
}

export class RaidPrepItemReadiness {
    @field(Number)
    itemId!: number;
    @field(String)
    itemName!: string;
    @field(Number)
    requiredQuantity!: number;
    @field(Number)
    observedQuantity?: number;
    @field(Number)
    freshUsableQuantity!: number;
    @field(Boolean)
    isReady!: boolean;
    @field(Boolean)
    canCollectMail!: boolean;
    @field(Number)
    missingQuantity?: number;
    @field(RaidPrepHolding, true)
    holdings!: RaidPrepHolding[];
}

export class RaidPrepManualCheck {
    @field(Number)
    index!: number;
    @field(String)
    text!: string;
    @field(Boolean)
    isChecked!: boolean;
}

export class RaidPrepChecklist {
    @field(ConsumableNeedRow, true)
    substitutions?: ConsumableNeedRow[];
    @field(RaidPrepAssignment)
    assignment!: RaidPrepAssignment;
    @field(RaidPrepItemReadiness, true)
    items!: RaidPrepItemReadiness[];
    @field(RaidPrepManualCheck, true)
    manualChecks!: RaidPrepManualCheck[];
    @field(Number)
    readyCount!: number;
    @field(Number)
    totalCount!: number;
}

export class RaidPrepOverview {
    @field(Guid)
    workspaceId!: Guid;
    @field(RaidPrepTemplate, true)
    templates!: RaidPrepTemplate[];
    @field(RaidPrepChecklist, true)
    checklists!: RaidPrepChecklist[];
}

export interface RaidPrepInWorkspaceParameters {
    workspaceId: Guid;
}

export class RaidPrepInWorkspace extends ObservableQueryFor<RaidPrepOverview[], RaidPrepInWorkspaceParameters> {
    static readonly sliceLocation = new SliceLocation('Progression', 'RaidPrep', 'Readiness');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.RaidPrep.Readiness.RaidPrepOverview', 'Progression', 'RaidPrep', 'Readiness');
    readonly route = '/api/progression/raid-prep/readiness/raid-prep-in-workspace';
    readonly queryName = 'ForeverAtlas.Progression.RaidPrep.Readiness.RaidPrepOverview.RaidPrepInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: RaidPrepOverview[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];
    readonly requiredRequestParameters = ['workspaceId'];
    workspaceId!: Guid;

    constructor() {
        super(RaidPrepOverview, true);
    }

    static use(args?: RaidPrepInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<RaidPrepOverview[]>, SetSorting] {
        return useObservableQuery<RaidPrepOverview[], RaidPrepInWorkspace, RaidPrepInWorkspaceParameters>(RaidPrepInWorkspace, args, sorting);
    }

    static when(condition: boolean): ObservableQueryWhen<RaidPrepInWorkspace, RaidPrepOverview[], RaidPrepInWorkspaceParameters> {
        return new ObservableQueryWhen<RaidPrepInWorkspace, RaidPrepOverview[], RaidPrepInWorkspaceParameters>(RaidPrepInWorkspace, condition);
    }
}
