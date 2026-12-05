// Hand-written stand-in for the Arc proxy; regenerate from OpportunityAlert.cs with the backend build.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface OpportunityAlertsForWorkspaceParameters {
    workspaceId: Guid;
}

export class OpportunityAlertsForWorkspace extends ObservableQueryFor<OpportunityAlert[], OpportunityAlertsForWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Market', 'Opportunities', 'Alerts');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Opportunities.Alerts.OpportunityAlert', 'Market', 'Opportunities', 'Alerts');
    readonly route = '/api/market/opportunities/alerts/opportunity-alerts-for-workspace';
    readonly queryName = 'ForeverAtlas.Market.Opportunities.Alerts.OpportunityAlert.OpportunityAlertsForWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: OpportunityAlert[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];
    workspaceId!: Guid;

    constructor() {
        super(OpportunityAlert, true);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId'];
    }

    static use(args: OpportunityAlertsForWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<OpportunityAlert[]>, SetSorting] {
        return useObservableQuery<OpportunityAlert[], OpportunityAlertsForWorkspace, OpportunityAlertsForWorkspaceParameters>(OpportunityAlertsForWorkspace, args, sorting);
    }
}

export class OpportunityAlert {
    @field(String) key!: string;
    @field(String) subjectKey!: string;
    @field(String) marketKey!: string;
    @field(Number) itemId!: number;
    @field(String) itemName?: string;
    @field(Number) askCopper!: number;
    @field(String) direction!: string;
    @field(String) source!: string;
    @field(Date) observedAt!: Date;
    @field(Date) validUntil!: Date;
}
