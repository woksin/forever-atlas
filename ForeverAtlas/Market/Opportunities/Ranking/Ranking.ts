// Hand-written Cratis proxy for ForeverAtlas.Market.Opportunities.Ranking.PersonalOpportunityPage.
import { QueryFor, QueryResultWithState } from '@cratis/arc/queries';
import { PerformQuery, QueryWhen, SetSorting, useQuery, useSuspenseQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { OpportunityCandidate } from '../Candidates/Candidates';

export interface PersonalOpportunitiesParameters {
    workspaceId: Guid;
    marketKey: string;
}

export class PersonalOpportunities extends QueryFor<PersonalOpportunityPage, PersonalOpportunitiesParameters> {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Market', 'Opportunities', 'Ranking');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Market.Opportunities.Ranking.PersonalOpportunityPage', 'Market', 'Opportunities', 'Ranking');
    readonly route: string = '/api/market/opportunities/ranking/personal-opportunities';
    readonly queryName: string = 'ForeverAtlas.Market.Opportunities.Ranking.PersonalOpportunityPage.PersonalOpportunities';
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly defaultValue: PersonalOpportunityPage = {} as PersonalOpportunityPage;

    constructor() {
        super(PersonalOpportunityPage, false);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId', 'marketKey'];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('marketKey', String, false),
    ];

    workspaceId!: Guid;
    marketKey!: string;

    static use(args?: PersonalOpportunitiesParameters): [QueryResultWithState<PersonalOpportunityPage>, PerformQuery<PersonalOpportunitiesParameters>, SetSorting] {
        return useQuery<PersonalOpportunityPage, PersonalOpportunities, PersonalOpportunitiesParameters>(PersonalOpportunities, args);
    }

    static useSuspense(args?: PersonalOpportunitiesParameters): [QueryResultWithState<PersonalOpportunityPage>, PerformQuery<PersonalOpportunitiesParameters>, SetSorting] {
        return useSuspenseQuery<PersonalOpportunityPage, PersonalOpportunities, PersonalOpportunitiesParameters>(PersonalOpportunities, args);
    }

    static when(condition: boolean): QueryWhen<PersonalOpportunities, PersonalOpportunityPage, PersonalOpportunitiesParameters> {
        return new QueryWhen<PersonalOpportunities, PersonalOpportunityPage, PersonalOpportunitiesParameters>(PersonalOpportunities, condition);
    }
}

export class PersonalOutcome {
    @field(String)
    kind!: string;
    @field(Number)
    targetUnits!: number;
    @field(String)
    cashDeltaCopper!: string;
    @field(String)
    residualCopper!: string;
    @field(String)
    economicGainCopper!: string;
}

export class PersonalScenarios {
    @field(String)
    inputSource!: string;
    @field(Number)
    horizonHours!: number;
    @field(String)
    targetCopper!: string;
    @field(String)
    fallbackCopper!: string;
    @field(Number)
    feeBasisPoints!: number;
    @field(String)
    lostDepositCopper!: string;
    @field(String)
    openDepositCopper!: string;
    @field(Number)
    minimumTargetUnits?: number;
    @field(String)
    breakEvenCopper?: string;
    @field(String)
    worstLossCopper!: string;
    @field(Number)
    baseRoiPercent?: number;
    @field(PersonalOutcome, true)
    outcomes!: PersonalOutcome[];
}

export class PersonalEvidenceRights {
    @field(Boolean)
    retention!: boolean;
    @field(Boolean)
    export!: boolean;
    @field(Boolean)
    aiDisclosure!: boolean;
}

export class PersonalGate {
    @field(String)
    gate!: string;
    @field(String)
    status!: string;
    @field(Number)
    itemId?: number;
}

export class PersonalOpportunity {
    @field(OpportunityCandidate)
    candidate!: OpportunityCandidate;
    @field(String)
    id!: string;
    @field(String)
    strategy!: string;
    @field(Guid)
    characterId?: Guid;
    @field(String)
    characterName?: string;
    @field(Number)
    units?: number;
    @field(String)
    acquisitionCopper?: string;
    @field(String)
    requiredCopper?: string;
    @field(String)
    economicCostCopper?: string;
    @field(String)
    scoreCopper?: string;
    @field(Number)
    competitorUnits?: number;
    @field(Number)
    marketSharePercent?: number;
    @field(Number)
    cashRecoveryHours?: number;
    @field(Number)
    activeHours?: number;
    @field(Number)
    rank?: number;
    @field(Number)
    selection?: number;
    @field(String)
    exclusion!: string;
    @field(String)
    status!: string;
    @field(String)
    reason?: string;
    @field(String)
    manualPurchase!: string;
    @field(PersonalGate, true)
    gates!: PersonalGate[];
    @field(PersonalEvidenceRights)
    rights!: PersonalEvidenceRights;
    @field(PersonalScenarios)
    scenarios?: PersonalScenarios;
}

export class PersonalOpportunityPage {
    @field(String)
    reason?: string;
    @field(String)
    spendableCopper?: string;
    @field(Boolean)
    truncated!: boolean;
    @field(PersonalOpportunity, true)
    rows!: PersonalOpportunity[];
}
