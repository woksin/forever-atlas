// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface TradePerformanceInWorkspaceParameters {
    workspaceId: Guid;
    days: number;
    timeZoneId: string;
}

export class TradePerformanceInWorkspace extends ObservableQueryFor<TradePerformance, TradePerformanceInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Market', 'Portfolio', 'TradePerformance');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Portfolio.TradePerformance.TradePerformance', 'Market', 'Portfolio', 'TradePerformance');
    readonly route = '/api/market/portfolio/trade-performance/trade-performance-in-workspace';
    readonly queryName = 'ForeverAtlas.Market.Portfolio.TradePerformance.TradePerformance.TradePerformanceInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: TradePerformance = {} as TradePerformance;

    constructor() {
        super(TradePerformance, false);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId', 'days', 'timeZoneId'];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('days', Number, false),
        new ParameterDescriptor('timeZoneId', String, false),
    ];

    workspaceId!: Guid;
    days!: number;
    timeZoneId!: string;

    static use(args: TradePerformanceInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<TradePerformance>, SetSorting] {
        return useObservableQuery<TradePerformance, TradePerformanceInWorkspace, TradePerformanceInWorkspaceParameters>(TradePerformanceInWorkspace, args, sorting);
    }
}

export class RealizedAuctionSales {
    @field(Number) invoices!: number;
    @field(Number) unitsSold?: number;
    @field(Number) grossCopper!: number;
    @field(Number) feesCopper!: number;
    @field(Number) returnedDepositCopper!: number;
    @field(Number) netCopper!: number;
    @field(Number) costBasisCopper?: number;
    @field(Number) marginCopper?: number;
}

export class CurrentManualHolding {
    @field(Number) quantity!: number;
    @field(Number) costBasisCopper!: number;
    @field(Number) unrealizedCopper?: number;
    @field(Date) referenceObservedAt?: Date;
    @field(Boolean) isFixture!: boolean;
}

export class ItemTradingPerformance {
    @field(String) key!: string;
    @field(String) market!: string;
    @field(Number) itemId?: number;
    @field(String) itemName!: string;
    @field(RealizedAuctionSales) sales?: RealizedAuctionSales;
    @field(Number) listingsPastScheduledEnd!: number;
    @field(CurrentManualHolding) holding?: CurrentManualHolding;
}

export class TradePerformance {
    @field(String) fromDate!: string;
    @field(String) throughDate!: string;
    @field(ItemTradingPerformance, true) rows!: ItemTradingPerformance[];
    @field(String) inputError?: string;
}
