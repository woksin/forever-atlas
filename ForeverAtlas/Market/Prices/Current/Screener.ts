// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy in the generated style.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { ObservableQueryWhen, SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { PriceHistoryDepth } from '../CrossMarket/CrossMarket';

export class ScreenerAsk {
    @field(Number)
    copper!: number;
    @field(Date)
    observedAt!: Date;
}

export class ScreenerPrice {
    @field(String)
    marketKey!: string;
    @field(Number)
    itemId!: number;
    @field(String)
    itemName!: string;
    @field(String)
    category!: string;
    @field(Number)
    askCopper?: number;
    @field(Number)
    referenceCopper?: number;
    @field(Number)
    depthNearAskQuantity?: number;
    @field(Number)
    listings?: number;
    @field(Number)
    spreadCopper?: number;
    @field(Number)
    change24hPercent?: number;
    @field(Number)
    change7dPercent?: number;
    @field(Number)
    volatilityPercent?: number;
    @field(String)
    confidence!: string;
    @field(Date)
    observedAt!: Date;
    @field(String)
    providerId!: string;
    @field(String)
    factType!: string;
    @field(Boolean)
    isFixture!: boolean;
    @field(PriceHistoryDepth)
    referenceHistoryDepth!: PriceHistoryDepth;
    @field(PriceHistoryDepth)
    askHistoryDepth!: PriceHistoryDepth;
    @field(ScreenerAsk)
    lowAsk?: ScreenerAsk;
    @field(ScreenerAsk)
    highAsk?: ScreenerAsk;
    @field(ScreenerAsk)
    latestAsk?: ScreenerAsk;
}

export interface ScreenerPricesInWorkspaceParameters {
    workspaceId: Guid;
    marketKey: string;
}

export class ScreenerPricesInWorkspace extends ObservableQueryFor<ScreenerPrice[], ScreenerPricesInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Market', 'Prices', 'Current');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Prices.Current.ScreenerPrice', 'Market', 'Prices', 'Current');
    readonly route = '/api/market/prices/current/screener-prices-in-workspace';
    readonly queryName = 'ForeverAtlas.Market.Prices.Current.ScreenerPrice.ScreenerPricesInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: ScreenerPrice[] = [];
    readonly parameterDescriptors = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('marketKey', String, false),
    ];

    workspaceId!: Guid;
    marketKey!: string;

    constructor() { super(ScreenerPrice, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'marketKey']; }

    static use(args?: ScreenerPricesInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<ScreenerPrice[]>, SetSorting] {
        return useObservableQuery<ScreenerPrice[], ScreenerPricesInWorkspace, ScreenerPricesInWorkspaceParameters>(ScreenerPricesInWorkspace, args, sorting);
    }

    static when(condition: boolean) {
        return new ObservableQueryWhen<ScreenerPricesInWorkspace, ScreenerPrice[], ScreenerPricesInWorkspaceParameters>(ScreenerPricesInWorkspace, condition);
    }
}
