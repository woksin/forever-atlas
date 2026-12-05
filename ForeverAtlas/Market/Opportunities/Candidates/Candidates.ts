// Hand-written Cratis proxy for ForeverAtlas.Market.Opportunities.Candidates.GenericOpportunityPage.
import { QueryFor, QueryResultWithState } from '@cratis/arc/queries';
import { PerformQuery, QueryWhen, SetSorting, useQuery, useSuspenseQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { DemandWindow } from '../Demand/Demand';

export interface GenericOpportunitiesInMarketParameters {
    workspaceId: Guid;
    marketKey: string;
    page: number;
    strategy?: string;
    sort?: string;
    candidateId?: string;
    expectedVersion?: string;
}

export class GenericOpportunitiesInMarket extends QueryFor<GenericOpportunityPage, GenericOpportunitiesInMarketParameters> {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Market', 'Opportunities', 'Candidates');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Market.Opportunities.Candidates.GenericOpportunityPage', 'Market', 'Opportunities', 'Candidates');
    readonly route: string = '/api/market/opportunities/candidates/generic-opportunities-in-market';
    readonly queryName: string = 'ForeverAtlas.Market.Opportunities.Candidates.GenericOpportunityPage.GenericOpportunitiesInMarket';
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly defaultValue: GenericOpportunityPage = {} as GenericOpportunityPage;

    constructor() {
        super(GenericOpportunityPage, false);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId', 'marketKey', 'page'];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('marketKey', String, false),
        new ParameterDescriptor('page', Number, false),
        new ParameterDescriptor('strategy', String, false),
        new ParameterDescriptor('sort', String, false),
        new ParameterDescriptor('candidateId', String, false),
        new ParameterDescriptor('expectedVersion', String, false),
    ];

    workspaceId!: Guid;
    marketKey!: string;
    page!: number;
    strategy?: string;
    sort?: string;
    candidateId?: string;
    expectedVersion?: string;

    static use(args?: GenericOpportunitiesInMarketParameters): [QueryResultWithState<GenericOpportunityPage>, PerformQuery<GenericOpportunitiesInMarketParameters>, SetSorting] {
        return useQuery<GenericOpportunityPage, GenericOpportunitiesInMarket, GenericOpportunitiesInMarketParameters>(GenericOpportunitiesInMarket, args);
    }

    static useSuspense(args?: GenericOpportunitiesInMarketParameters): [QueryResultWithState<GenericOpportunityPage>, PerformQuery<GenericOpportunitiesInMarketParameters>, SetSorting] {
        return useSuspenseQuery<GenericOpportunityPage, GenericOpportunitiesInMarket, GenericOpportunitiesInMarketParameters>(GenericOpportunitiesInMarket, args);
    }

    static when(condition: boolean): QueryWhen<GenericOpportunitiesInMarket, GenericOpportunityPage, GenericOpportunitiesInMarketParameters> {
        return new QueryWhen<GenericOpportunitiesInMarket, GenericOpportunityPage, GenericOpportunitiesInMarketParameters>(GenericOpportunitiesInMarket, condition);
    }
}

export class CandidateAsk {
    @field(String)
    totalCopper!: string;
    @field(Number)
    units!: number;
    @field(String)
    wholeUnitCopper?: string;
}

export class CandidateAcquisition {
    @field(String)
    buyoutCopper!: string;
    @field(Number)
    units!: number;
    @field(Number)
    prefixTiers?: number;
    @field(CandidateAsk)
    averageAsk!: CandidateAsk;
    @field(CandidateAsk)
    marginalAsk!: CandidateAsk;
    @field(CandidateAsk)
    nextAsk?: CandidateAsk;
    @field(Number)
    gapPercent?: number;
    @field(Number)
    referencePremiumPercent?: number;
}

export class CandidateEvidence {
    @field(String)
    source!: string;
    @field(String)
    snapshotId!: string;
    @field(String)
    gameBuild!: string;
    @field(String)
    coverage!: string;
    @field(Date)
    observedAt!: Date;
    @field(Date)
    retrievedAt!: Date;
    @field(Date)
    validUntil!: Date;
    @field(String, true)
    sources!: string[];
    @field(String, true)
    snapshotIds!: string[];
    @field(Date)
    oldestObservedAt!: Date;
    @field(Boolean)
    aiDisclosurePermitted!: boolean;
    @field(DemandWindow, true)
    demandWindows?: DemandWindow[];
}

export class ReplayScorecard {
    @field(Number)
    cutoffs!: number;
    @field(Number)
    paired!: number;
    @field(Number)
    warmingUp!: number;
    @field(Number)
    unfilled!: number;
    @field(Number)
    missingRealized!: number;
    @field(Number)
    refillV1Mae?: number;
    @field(Number)
    refillReplayMae?: number;
    @field(Number)
    sellThroughV1Mae?: number;
    @field(Number)
    sellThroughReplayMae?: number;
    @field(Boolean)
    improves!: boolean;
}

export class OpportunityCalibration {
    @field(String)
    status!: string;
    @field(Number)
    minimumPairedCutoffs!: number;
    @field(ReplayScorecard)
    scorecard?: ReplayScorecard;
}

export class OpportunityCandidate {
    @field(String)
    id!: string;
    @field(String)
    version!: string;
    @field(Guid)
    workspaceId!: Guid;
    @field(String)
    marketKey!: string;
    @field(Guid)
    itemId!: Guid;
    @field(String)
    strategy!: string;
    @field(String)
    status!: string;
    @field(String)
    reason!: string;
    @field(Date)
    evaluatedAt!: Date;
    @field(String)
    modelVersion!: string;
    @field(Boolean)
    isFixture!: boolean;
    @field(CandidateEvidence)
    evidence!: CandidateEvidence;
    @field(CandidateAsk)
    observedAsk?: CandidateAsk;
    @field(String)
    referenceCopper?: string;
    @field(Number)
    discountPercent?: number;
    @field(String)
    summaryMedianCopper?: string;
    @field(Number)
    refillUnitsPerHour?: number;
    @field(Number)
    observationCount!: number;
    @field(Boolean)
    warmingUp!: boolean;
    @field(CandidateAcquisition)
    acquisition?: CandidateAcquisition;
    @field(Number)
    itemNumber?: number;
    @field(String)
    itemName?: string;
    @field(OpportunityCalibration)
    calibration?: OpportunityCalibration;
}

export class GenericOpportunityPage {
    @field(String)
    status!: string;
    @field(String)
    reason?: string;
    @field(OpportunityCandidate, true)
    rows!: OpportunityCandidate[];
    @field(Boolean)
    hasMore!: boolean;
}
