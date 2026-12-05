// Hand-written Arc proxy.
import { Guid, field } from '@cratis/fundamentals';
import { QueryFor } from '@cratis/arc/queries';
import { QueryWhen } from '@cratis/arc.react/queries';
import { ParameterDescriptor, PartIdentity, SliceLocation } from '@cratis/arc/reflection';
import { BasketItem } from '../PriceBasketEvents';
import { BasketItemBasis, IndexPoint } from '../InflationIndexCalculator';
import { MissingDataPolicy } from '../MissingDataPolicy';

export class InflationIndexSeries {
    @field(Guid) basketId!: Guid;
    @field(String) name!: string;
    @field(Number) version!: number;
    @field(Number) latestVersion!: number;
    @field(String) market!: string;
    @field(BasketItem, true) items!: BasketItem[];
    @field(Date) basePeriodStart!: Date;
    @field(Date) basePeriodEnd!: Date;
    @field(Number) policy!: MissingDataPolicy;
    @field(Number) baseValue!: number;
    @field(Number) minimumCoverage!: number;
    @field(Boolean) isFixture!: boolean;
    @field(String) sourceLabel!: string;
    @field(String) priceBasis!: string;
    @field(Date) computedAt!: Date;
    @field(BasketItemBasis, true) itemBases!: BasketItemBasis[];
    @field(IndexPoint, true) points!: IndexPoint[];
}

interface Parameters { basketId: Guid; market: string; version?: number }

export class InflationIndex extends QueryFor<InflationIndexSeries, Parameters> {
    static readonly sliceLocation = new SliceLocation('Forecasting', 'Index.PriceBaskets', 'Series');
    static readonly part = new PartIdentity('ForeverAtlas.Forecasting.Index.PriceBaskets.Series.InflationIndexSeries', 'Forecasting', 'Index.PriceBaskets', 'Series');
    readonly route = '/api/forecasting/index/price-baskets/series/inflation-index';
    readonly queryName = 'ForeverAtlas.Forecasting.Index.PriceBaskets.Series.InflationIndexSeries.InflationIndex';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue = {} as InflationIndexSeries;
    readonly requiredRequestParameters = ['basketId', 'market'];
    readonly parameterDescriptors = [new ParameterDescriptor('basketId', Guid, false), new ParameterDescriptor('market', String, false), new ParameterDescriptor('version', Number, false)];

    constructor() { super(InflationIndexSeries, false); }

    static when(condition: boolean) { return new QueryWhen<InflationIndex, InflationIndexSeries, Parameters>(InflationIndex, condition); }
}
