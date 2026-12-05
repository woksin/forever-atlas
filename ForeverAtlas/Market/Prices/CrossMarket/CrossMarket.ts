// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface MarketReferencesForItemParameters {
    workspaceId: Guid;
    itemId: number;
}

export class MarketReferencesForItem extends ObservableQueryFor<MarketReference[], MarketReferencesForItemParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Market', 'Prices', 'CrossMarket');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Prices.CrossMarket.MarketReference', 'Market', 'Prices', 'CrossMarket');
    readonly route = '/api/market/prices/cross-market/market-references-for-item';
    readonly queryName = 'ForeverAtlas.Market.Prices.CrossMarket.MarketReference.MarketReferencesForItem';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: MarketReference[] = [];

    constructor() {
        super(MarketReference, true);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId', 'itemId'];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('itemId', Number, false),
    ];

    workspaceId!: Guid;
    itemId!: number;

    static use(args?: MarketReferencesForItemParameters, sorting?: Sorting): [QueryResultWithState<MarketReference[]>, SetSorting] {
        return useObservableQuery<MarketReference[], MarketReferencesForItem, MarketReferencesForItemParameters>(MarketReferencesForItem, args, sorting);
    }
}

export class PriceHistoryDepth {
    @field(Number)
    scans!: number;
    @field(Number)
    days!: number;
    @field(Boolean)
    isWarmingUp!: boolean;
}

export class NeutralMarketHint {
    @field(String)
    destination!: string;
    @field(Number)
    spreadAfterCutCopper!: number;
    @field(Number)
    cutBasisPoints!: number;
    @field(Number)
    depositCopper?: number;
    @field(String)
    feeSource!: string;
}

export class MarketReference {
    @field(String)
    marketKey!: string;
    @field(String)
    providerId!: string;
    @field(String)
    factType!: string;
    @field(Boolean)
    isFixture!: boolean;
    @field(Date)
    observedAt!: Date;
    @field(Number)
    referenceCopper?: number;
    @field(PriceHistoryDepth)
    historyDepth!: PriceHistoryDepth;
    @field(Boolean)
    canRedistribute!: boolean;
    @field(Boolean)
    canDiscloseToAi!: boolean;
    @field(NeutralMarketHint, true)
    hints!: NeutralMarketHint[];
}
