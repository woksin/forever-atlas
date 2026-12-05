// Hand-written Cratis proxy for ForeverAtlas.Market.Opportunities.Plans.Outcomes.OpportunityOutcomes.
import { ObservableQueryFor } from '@cratis/arc/queries';
import { useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import type { LedgerOrigin } from '../../../../Ledger/LedgerOrigin';

export class OpportunityLedgerRow {
    @field(String) ledgerEntryId!: string;
    @field(Number) origin?: LedgerOrigin;
    @field(Guid) characterId?: Guid;
    @field(Date) at?: Date;
    @field(String) description?: string;
    @field(String) copper?: string;
    @field(Boolean) suggested!: boolean;
}

export class OpportunityOutcomes {
    @field(String) proceedsCopper?: string;
    @field(String) costsCopper?: string;
    @field(String) realizedCopper?: string;
    @field(OpportunityLedgerRow, true) linked!: OpportunityLedgerRow[];
    @field(OpportunityLedgerRow, true) candidates!: OpportunityLedgerRow[];
}

interface OutcomeForPlanParameters { workspaceId: Guid; planId: Guid; }

export class OutcomeForPlan extends ObservableQueryFor<OpportunityOutcomes[], OutcomeForPlanParameters> {
    static readonly sliceLocation = new SliceLocation('Market', 'Opportunities.Plans', 'Outcomes');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Opportunities.Plans.Outcomes.OpportunityOutcomes', 'Market', 'Opportunities.Plans', 'Outcomes');
    readonly route = '/api/market/opportunities/plans/outcomes/outcome-for-plan';
    readonly queryName = 'ForeverAtlas.Market.Opportunities.Plans.Outcomes.OpportunityOutcomes.OutcomeForPlan';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: OpportunityOutcomes[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('planId', Guid, false)];
    workspaceId!: Guid;
    planId!: Guid;

    constructor() { super(OpportunityOutcomes, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'planId']; }

    static use(args: OutcomeForPlanParameters) {
        return useObservableQuery<OpportunityOutcomes[], OutcomeForPlan, OutcomeForPlanParameters>(OutcomeForPlan, args);
    }
}
