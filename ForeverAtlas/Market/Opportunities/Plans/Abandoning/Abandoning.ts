// Hand-written Cratis proxy for ForeverAtlas.Market.Opportunities.Plans.Abandoning.AbandonOpportunityPlan.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface IAbandonOpportunityPlan {
    workspaceId?: Guid;
    planId?: Guid;
}

export class AbandonOpportunityPlan extends Command<IAbandonOpportunityPlan> implements IAbandonOpportunityPlan {
    static readonly sliceLocation = new SliceLocation('Market', 'Opportunities.Plans', 'Abandoning');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Opportunities.Plans.Abandoning.AbandonOpportunityPlan', 'Market', 'Opportunities.Plans', 'Abandoning');
    readonly route = '/api/market/opportunities/plans/abandoning';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('planId', Guid, false),
    ];

    #workspaceId?: Guid;
    #planId?: Guid;

    constructor() { super(Object, false); }

    get requestParameters(): string[] { return []; }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    get planId(): Guid | undefined { return this.#planId; }
    set planId(value: Guid | undefined) {
        this.#planId = value;
        this.propertyChanged('planId');
    }

    static use(initialValues?: IAbandonOpportunityPlan) {
        return useCommand<AbandonOpportunityPlan, IAbandonOpportunityPlan>(AbandonOpportunityPlan, initialValues);
    }
}
