// Hand-written Arc proxy; replace on the next proxy generation.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { ObservableQueryWhen, SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { ParameterDescriptor, PartIdentity, SliceLocation } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class RaidPrepSummary {
    @field(Guid)
    workspaceId!: Guid;
    @field(Guid)
    raidPlanId!: Guid;
    @field(Date)
    plannedAt!: Date;
    @field(Number)
    readyCount!: number;
    @field(Number)
    totalCount!: number;
}

export interface LinkedRaidPrepInWorkspaceParameters {
    workspaceId: Guid;
}

export class LinkedRaidPrepInWorkspace extends ObservableQueryFor<RaidPrepSummary[], LinkedRaidPrepInWorkspaceParameters> {
    static readonly sliceLocation = new SliceLocation('Progression', 'RaidPrep', 'Summary');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.RaidPrep.Summary.RaidPrepSummary', 'Progression', 'RaidPrep', 'Summary');
    readonly route = '/api/progression/raid-prep/summary/linked-raid-prep-in-workspace';
    readonly queryName = 'ForeverAtlas.Progression.RaidPrep.Summary.RaidPrepSummary.LinkedRaidPrepInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: RaidPrepSummary[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];
    readonly requiredRequestParameters = ['workspaceId'];
    workspaceId!: Guid;

    constructor() {
        super(RaidPrepSummary, true);
    }

    static use(args?: LinkedRaidPrepInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<RaidPrepSummary[]>, SetSorting] {
        return useObservableQuery<RaidPrepSummary[], LinkedRaidPrepInWorkspace, LinkedRaidPrepInWorkspaceParameters>(LinkedRaidPrepInWorkspace, args, sorting);
    }

    static when(condition: boolean): ObservableQueryWhen<LinkedRaidPrepInWorkspace, RaidPrepSummary[], LinkedRaidPrepInWorkspaceParameters> {
        return new ObservableQueryWhen<LinkedRaidPrepInWorkspace, RaidPrepSummary[], LinkedRaidPrepInWorkspaceParameters>(LinkedRaidPrepInWorkspace, condition);
    }
}
