// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies (not generated in this change).
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';

export interface GoldHistoryInWorkspaceParameters {
    workspaceId: Guid;
}

export class GoldHistoryInWorkspace extends ObservableQueryFor<CharacterGoldHistory[], GoldHistoryInWorkspaceParameters> {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Goals', 'Gold', 'History');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Goals.Gold.History.CharacterGoldHistory', 'Goals', 'Gold', 'History');
    readonly route: string = '/api/goals/gold/history/gold-history-in-workspace';
    readonly queryName: string = 'ForeverAtlas.Goals.Gold.History.CharacterGoldHistory.GoldHistoryInWorkspace';
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly defaultValue: CharacterGoldHistory[] = [];

    constructor() {
        super(CharacterGoldHistory, true);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId'];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
    ];

    workspaceId!: Guid;

    static use(args?: GoldHistoryInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<CharacterGoldHistory[]>, SetSorting] {
        return useObservableQuery<CharacterGoldHistory[], GoldHistoryInWorkspace, GoldHistoryInWorkspaceParameters>(GoldHistoryInWorkspace, args, sorting);
    }
}

export class GoldObservation {
    @field(Date)
    observedAt!: Date;
    @field(Number)
    copper!: number;
    @field(Number)
    completeness!: SectionCompleteness;
}

export class CharacterGoldHistory {
    @field(Guid)
    id!: Guid;
    @field(Guid)
    workspaceId!: Guid;
    @field(Boolean)
    isDemo!: boolean;
    @field(GoldObservation, true)
    points!: GoldObservation[];
}
