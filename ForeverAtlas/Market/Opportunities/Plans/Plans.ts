// Hand-written Cratis proxy for ForeverAtlas.Market.Opportunities.Plans.OpportunityPlans.
import { ObservableQueryFor } from '@cratis/arc/queries';
import { useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class OpportunityItemClaim {
    @field(Number) itemId!: number;
    @field(Number) quantity!: number;
    @field(Guid) characterId?: Guid;
}

export class OpportunityPlanScenario {
    @field(String) marketKey!: string;
    @field(String) strategy!: string;
    @field(Number) itemNumber?: number;
    @field(String) modelVersion!: string;
    @field(Date) evaluatedAt!: Date;
}

export class OpportunityPlanEvidence {
    @field(String) version!: string;
    @field(String) source!: string;
    @field(String) snapshotId!: string;
    @field(String) gameBuild!: string;
    @field(Date) observedAt!: Date;
    @field(Date) retrievedAt!: Date;
    @field(Date) validUntil!: Date;
    @field(String, true) sources!: string[];
    @field(String, true) snapshotIds!: string[];
}

export enum OpportunityPlanState { Saved, Completed, Abandoned }

export class OpportunityPlans {
    @field(Guid) id!: Guid;
    @field(Guid) workspaceId!: Guid;
    @field(String) candidateKey!: string;
    @field(OpportunityPlanScenario) scenario!: OpportunityPlanScenario;
    @field(OpportunityPlanEvidence) evidence?: OpportunityPlanEvidence;
    @field(Date) validUntil!: Date;
    @field(OpportunityItemClaim, true) itemClaims!: OpportunityItemClaim[];
    @field(Number) goldBudgetCopper!: number;
    @field(Date) adoptedAt!: Date;
    @field(Number) state!: OpportunityPlanState;
    @field(Boolean) evidenceExpired!: boolean;
    @field(String, true) ledgerEntryIds!: string[];
}

interface PlansInWorkspaceParameters { workspaceId: Guid }

export class PlansInWorkspace extends ObservableQueryFor<OpportunityPlans[], PlansInWorkspaceParameters> {
    static readonly sliceLocation = new SliceLocation('Market', 'Opportunities', 'Plans');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Opportunities.Plans.OpportunityPlans', 'Market', 'Opportunities', 'Plans');
    readonly route = '/api/market/opportunities/plans/plans-in-workspace';
    readonly queryName = 'ForeverAtlas.Market.Opportunities.Plans.OpportunityPlans.PlansInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: OpportunityPlans[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];
    workspaceId!: Guid;

    constructor() { super(OpportunityPlans, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args?: PlansInWorkspaceParameters) {
        return useObservableQuery<OpportunityPlans[], PlansInWorkspace, PlansInWorkspaceParameters>(PlansInWorkspace, args);
    }
}
