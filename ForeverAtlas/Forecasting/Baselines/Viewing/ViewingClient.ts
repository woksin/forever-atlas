// Hand-written companions for additions to the Viewing slice pending proxy regeneration.
import { QueryFor } from '@cratis/arc/queries';
import { useQuery, QueryWhen } from '@cratis/arc.react/queries';
import { SliceLocation, PartIdentity, ParameterDescriptor } from '@cratis/arc/reflection';
import { ForecastForItem as BaseQuery } from './Viewing';
import type { ForecastContentMarker, ForecastView, ForecastForItemParameters, ForecastSeries } from './Viewing';
import type { ForecastQuantiles } from '../ForecastQuantiles';
import type { HistoryDepth } from '../../../Economy/Pricing/PriceHistoryLabel';

export interface ForecastEventAdjustment {
    applied: boolean;
    range: ForecastQuantiles;
    events: (ForecastContentMarker & { label?: string })[];
    evaluated: number;
    historicalEvents: number;
    adjustedRelativeError?: number;
    controlRelativeError?: number;
    adjustedCoverage?: number;
    controlCoverage?: number;
}

interface ForecastViewWithAdjustment extends ForecastView {
    historyDepth?: HistoryDepth;
    eventAdjustment?: ForecastEventAdjustment;
}

export class ForecastForItem extends QueryFor<ForecastViewWithAdjustment, ForecastForItemParameters> {
    static readonly sliceLocation = BaseQuery.sliceLocation;
    static readonly part = BaseQuery.part;
    readonly route = '/api/forecasting/baselines/viewing/forecast-for-item';
    readonly queryName = 'ForeverAtlas.Forecasting.Baselines.Viewing.ForecastView.ForecastForItem';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue = {} as ForecastViewWithAdjustment;
    readonly requiredRequestParameters = ['horizon', 'item', 'market'];
    readonly parameterDescriptors = [new ParameterDescriptor('horizon', Number), new ParameterDescriptor('item', String), new ParameterDescriptor('market', String)];

    constructor() { super(Object, false); }

    static when(condition: boolean) { return new QueryWhen<ForecastForItem, ForecastViewWithAdjustment, ForecastForItemParameters>(ForecastForItem, condition); }
}

export interface ForecastSeriesPage {
    series: ForecastSeries[];
    term: string;
    page: number;
    hasNext: boolean;
}

interface SearchSeriesParameters { term?: string; page: number }

export class SearchSeries extends QueryFor<ForecastSeriesPage, SearchSeriesParameters> {
    static readonly sliceLocation = new SliceLocation('Forecasting', 'Baselines', 'Viewing');
    static readonly part = new PartIdentity('ForeverAtlas.Forecasting.Baselines.Viewing.ForecastSeriesPage', 'Forecasting', 'Baselines', 'Viewing');
    readonly route = '/api/forecasting/baselines/viewing/search-series';
    readonly queryName = 'ForeverAtlas.Forecasting.Baselines.Viewing.ForecastSeriesPage.SearchSeries';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue = {} as ForecastSeriesPage;
    readonly requiredRequestParameters = ['page'];
    readonly parameterDescriptors = [new ParameterDescriptor('term', String, false), new ParameterDescriptor('page', Number, false)];

    constructor() { super(Object, false); }

    static use(args: SearchSeriesParameters) { return useQuery<ForecastSeriesPage, SearchSeries, SearchSeriesParameters>(SearchSeries, args); }
}
