// Hand-written Cratis proxy for ForeverAtlas.Market.Opportunities.Plans.Adopting.AdoptOpportunityPlan.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';
import type { OpportunityItemClaim } from '../Plans';

export interface IAdoptOpportunityPlan {
    workspaceId?: Guid;
    marketKey?: string;
    candidateKey?: string;
    expectedVersion?: string;
    itemClaims?: OpportunityItemClaim[];
    goldBudgetCopper?: number;
}

export class AdoptOpportunityPlan extends Command<IAdoptOpportunityPlan> implements IAdoptOpportunityPlan {
    static readonly sliceLocation = new SliceLocation('Market', 'Opportunities.Plans', 'Adopting');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Opportunities.Plans.Adopting.AdoptOpportunityPlan', 'Market', 'Opportunities.Plans', 'Adopting');
    readonly route = '/api/market/opportunities/plans/adopting';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('marketKey', String, false),
        new PropertyDescriptor('candidateKey', String, false),
        new PropertyDescriptor('expectedVersion', String, false),
        new PropertyDescriptor('itemClaims', Array, false),
        new PropertyDescriptor('goldBudgetCopper', Number, false),
    ];

    #workspaceId?: Guid;
    #marketKey?: string;
    #candidateKey?: string;
    #expectedVersion?: string;
    #itemClaims?: OpportunityItemClaim[];
    #goldBudgetCopper?: number;

    constructor() { super(Object, false); }

    get requestParameters(): string[] { return []; }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    get marketKey(): string | undefined { return this.#marketKey; }
    set marketKey(value: string | undefined) {
        this.#marketKey = value;
        this.propertyChanged('marketKey');
    }

    get candidateKey(): string | undefined { return this.#candidateKey; }
    set candidateKey(value: string | undefined) {
        this.#candidateKey = value;
        this.propertyChanged('candidateKey');
    }

    get expectedVersion(): string | undefined { return this.#expectedVersion; }
    set expectedVersion(value: string | undefined) {
        this.#expectedVersion = value;
        this.propertyChanged('expectedVersion');
    }

    get itemClaims(): OpportunityItemClaim[] | undefined { return this.#itemClaims; }
    set itemClaims(value: OpportunityItemClaim[] | undefined) {
        this.#itemClaims = value;
        this.propertyChanged('itemClaims');
    }

    get goldBudgetCopper(): number | undefined { return this.#goldBudgetCopper; }
    set goldBudgetCopper(value: number | undefined) {
        this.#goldBudgetCopper = value;
        this.propertyChanged('goldBudgetCopper');
    }

    static use(initialValues?: IAdoptOpportunityPlan) {
        return useCommand<AdoptOpportunityPlan, IAdoptOpportunityPlan>(AdoptOpportunityPlan, initialValues);
    }
}
