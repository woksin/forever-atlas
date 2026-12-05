// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies (not generated in this change).
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { GoldGoalStatus } from '../GoldGoalStatus';

export interface GoldGoalsInWorkspaceParameters {
    workspaceId: Guid;
    ruleset?: string;
}

export class GoldGoalsInWorkspace extends ObservableQueryFor<GoldGoalOverview[], GoldGoalsInWorkspaceParameters> {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Goals', 'Gold', 'Progress');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Goals.Gold.Progress.GoldGoalOverview', 'Goals', 'Gold', 'Progress');
    readonly route: string = '/api/goals/gold/progress/gold-goals-in-workspace';
    readonly queryName: string = 'ForeverAtlas.Goals.Gold.Progress.GoldGoalOverview.GoldGoalsInWorkspace';
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly defaultValue: GoldGoalOverview[] = [];

    constructor() {
        super(GoldGoalOverview, true);
    }

    get requiredRequestParameters(): string[] {
        return [
            'workspaceId',
        ];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('ruleset', String, false),
    ];

    workspaceId!: Guid;
    ruleset?: string;

    static use(args?: GoldGoalsInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<GoldGoalOverview[]>, SetSorting] {
        return useObservableQuery<GoldGoalOverview[], GoldGoalsInWorkspace, GoldGoalsInWorkspaceParameters>(GoldGoalsInWorkspace, args, sorting);
    }
}

export class GoldGoalFarmEstimate {
    @field(Number)
    sessionCount!: number;
    @field(Number)
    medianRealizedCopperPerHour!: number;
    @field(Number)
    activeHoursToTarget?: number;
}

export class GoldGoalProgress {
    @field(Guid)
    goalId!: Guid;
    @field(String)
    name!: string;
    @field(Number)
    targetCopper!: number;
    @field(Guid)
    characterId?: Guid;
    @field(Date)
    deadline?: Date;
    @field(Number)
    paceWindowDays!: number;
    @field(Number)
    dailyMinutes?: number;
    @field(Number)
    status!: GoldGoalStatus;
    @field(Number)
    observedCopper?: number;
    @field(Number)
    unobservedCharacters!: number;
    @field(Date)
    oldestGoldObservedAt?: Date;
    @field(Boolean)
    characterMissing!: boolean;
    @field(Number)
    remainingCopper?: number;
    @field(Number)
    paceCashFlows!: number;
    @field(Number)
    paceCopperPerDay?: number;
    @field(Date)
    projectedAt?: Date;
    @field(Number)
    requiredCopperPerDay?: number;
    @field(Number)
    requiredCopperPerHour?: number;
    @field(GoldGoalFarmEstimate)
    farmEstimate?: GoldGoalFarmEstimate;
}

export class GoldGoalOverview {
    @field(Guid)
    workspaceId!: Guid;
    @field(GoldGoalProgress, true)
    goals!: GoldGoalProgress[];
    @field(Number)
    observedAccountCopper?: number;
    @field(Number)
    charactersInWorkspace!: number;
    @field(Number)
    unobservedCharacters!: number;
    @field(Boolean)
    containsDemoData!: boolean;
    @field(Date)
    evaluatedAt!: Date;
}
