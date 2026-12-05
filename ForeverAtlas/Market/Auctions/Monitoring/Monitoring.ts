// Hand-written stand-in for the Arc proxy; regenerate from Monitoring.cs with the backend build.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { AuctionComparison } from './AuctionComparison';

export interface AuctionsInWorkspaceParameters {
    workspaceId: Guid;
}

export class AuctionsInWorkspace extends ObservableQueryFor<OwnAuction[], AuctionsInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Market', 'Auctions', 'Monitoring');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Auctions.Monitoring.OwnAuction', 'Market', 'Auctions', 'Monitoring');
    readonly route = '/api/market/auctions/monitoring/auctions-in-workspace';
    readonly queryName = 'ForeverAtlas.Market.Auctions.Monitoring.OwnAuction.AuctionsInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: OwnAuction[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];
    workspaceId!: Guid;

    constructor() {
        super(OwnAuction, true);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId'];
    }

    static use(args: AuctionsInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<OwnAuction[]>, SetSorting] {
        return useObservableQuery<OwnAuction[], AuctionsInWorkspace, AuctionsInWorkspaceParameters>(AuctionsInWorkspace, args, sorting);
    }
}

export class OwnListing {
    @field(String) key!: string;
    @field(String) characterName!: string;
    @field(String) auctionId?: string;
    @field(String) marketKey?: string;
    @field(Number) itemId!: number;
    @field(Number) quantity!: number;
    @field(Number) stackBuyoutCopper?: number;
    @field(Number) unitBuyoutCopper?: number;
    @field(Date) observedAt?: Date;
    @field(Date) expiresAt?: Date;
    @field(Boolean) isDemo!: boolean;
}

export class RetainedAsk {
    @field(String) itemName!: string;
    @field(Number) unitCopper?: number;
    @field(Date) observedAt!: Date;
    @field(String) providerId!: string;
    @field(String) factType!: string;
    @field(Boolean) isFixture!: boolean;
}

export class OwnAuction {
    @field(OwnListing) listing!: OwnListing;
    @field(RetainedAsk) ask?: RetainedAsk;
    @field(Number) comparison!: AuctionComparison;
}
