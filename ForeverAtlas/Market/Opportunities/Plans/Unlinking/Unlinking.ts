// Hand-written Cratis proxy for ForeverAtlas.Market.Opportunities.Plans.Unlinking.UnlinkOpportunityLedgerEntry.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface IUnlinkOpportunityLedgerEntry {
    workspaceId?: Guid;
    planId?: Guid;
    ledgerEntryId?: string;
}

export class UnlinkOpportunityLedgerEntry extends Command<IUnlinkOpportunityLedgerEntry> implements IUnlinkOpportunityLedgerEntry {
    static readonly sliceLocation = new SliceLocation('Market', 'Opportunities.Plans', 'Unlinking');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Opportunities.Plans.Unlinking.UnlinkOpportunityLedgerEntry', 'Market', 'Opportunities.Plans', 'Unlinking');
    readonly route = '/api/market/opportunities/plans/unlinking';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('planId', Guid, false),
        new PropertyDescriptor('ledgerEntryId', String, false),
    ];

    #workspaceId?: Guid;
    #planId?: Guid;
    #ledgerEntryId?: string;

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

    get ledgerEntryId(): string | undefined { return this.#ledgerEntryId; }
    set ledgerEntryId(value: string | undefined) {
        this.#ledgerEntryId = value;
        this.propertyChanged('ledgerEntryId');
    }

    static use(initialValues?: IUnlinkOpportunityLedgerEntry) {
        return useCommand<UnlinkOpportunityLedgerEntry, IUnlinkOpportunityLedgerEntry>(UnlinkOpportunityLedgerEntry, initialValues);
    }
}
