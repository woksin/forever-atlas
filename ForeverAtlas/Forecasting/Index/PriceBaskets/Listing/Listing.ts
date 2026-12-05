// Hand-written Arc proxy.
import { Guid, field } from '@cratis/fundamentals';
import { ObservableQueryFor } from '@cratis/arc/queries';
import { useObservableQuery } from '@cratis/arc.react/queries';
import { PartIdentity, SliceLocation } from '@cratis/arc/reflection';
import { BasketItem } from '../PriceBasketEvents';
import { MissingDataPolicy } from '../MissingDataPolicy';

export class PriceBasketVersion {
    @field(Number) version!: number;
    @field(BasketItem, true) items!: BasketItem[];
    @field(Date) basePeriodStart!: Date;
    @field(Date) basePeriodEnd!: Date;
    @field(Number) policy!: MissingDataPolicy;
    @field(Date) definedAt!: Date;
}

export class PriceBasket {
    @field(Guid) id!: Guid;
    @field(String) name!: string;
    @field(Number) latestVersion!: number;
    @field(PriceBasketVersion, true) versions!: PriceBasketVersion[];
    @field(Boolean) isBuiltIn!: boolean;
    @field(Number) preferredVersion?: number;
}

export class AllPriceBaskets extends ObservableQueryFor<PriceBasket[]> {
    static readonly sliceLocation = new SliceLocation('Forecasting', 'Index.PriceBaskets', 'Listing');
    static readonly part = new PartIdentity('ForeverAtlas.Forecasting.Index.PriceBaskets.Listing.PriceBasket', 'Forecasting', 'Index.PriceBaskets', 'Listing');
    readonly route = '/api/forecasting/index/price-baskets/listing/all-price-baskets';
    readonly queryName = 'ForeverAtlas.Forecasting.Index.PriceBaskets.Listing.PriceBasket.AllPriceBaskets';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: PriceBasket[] = [];
    readonly requiredRequestParameters: string[] = [];
    readonly parameterDescriptors = [];

    constructor() { super(PriceBasket, true); }

    static use() { return useObservableQuery<PriceBasket[], AllPriceBaskets>(AllPriceBaskets); }
}
