// Hand-written Arc proxy.
import { Guid, field } from '@cratis/fundamentals';
import { QueryFor } from '@cratis/arc/queries';
import { QueryWhen } from '@cratis/arc.react/queries';
import { ParameterDescriptor, PartIdentity, SliceLocation } from '@cratis/arc/reflection';
import { ForecastHorizon } from '../../ForecastHorizon';

export class CalendarWhatIf {
    @field(String) kind!: 'weekly' | 'daily' | 'holiday' | 'world';
    @field(String) label!: string;
    @field(Date) at!: Date;
    @field(Number) lowCopper!: number;
    @field(Number) highCopper!: number;
}

export class AnalogWhatIf {
    @field(Number) lowReturn!: number;
    @field(Number) highReturn!: number;
    @field(String, true) peers!: string[];
    @field(Number) classId!: number;
    @field(Number) subclassId!: number;
    @field(Number) itemLevelFrom!: number;
    @field(Number) itemLevelTo!: number;
}

export class ForecastScenarioView {
    @field(String) market!: string;
    @field(String) item!: string;
    @field(Number) horizon!: ForecastHorizon;
    @field(Guid) workspaceId!: Guid;
    @field(Boolean) isColdStart!: boolean;
    @field(AnalogWhatIf) analog?: AnalogWhatIf;
    @field(CalendarWhatIf, true) calendar!: CalendarWhatIf[];
}

interface Parameters { workspaceId: Guid; market: string; item: string; horizon: ForecastHorizon }

export class ScenariosForItem extends QueryFor<ForecastScenarioView, Parameters> {
    static readonly sliceLocation = new SliceLocation('Forecasting', 'Baselines', 'Scenarios');
    static readonly part = new PartIdentity('ForeverAtlas.Forecasting.Baselines.Scenarios.ForecastScenarioView', 'Forecasting', 'Baselines', 'Scenarios');
    readonly route = '/api/forecasting/baselines/scenarios/scenarios-for-item';
    readonly queryName = 'ForeverAtlas.Forecasting.Baselines.Scenarios.ForecastScenarioView.ScenariosForItem';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue = {} as ForecastScenarioView;
    readonly requiredRequestParameters = ['workspaceId', 'market', 'item', 'horizon'];
    readonly parameterDescriptors = [
        new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('market', String, false),
        new ParameterDescriptor('item', String, false), new ParameterDescriptor('horizon', Number, false),
    ];

    constructor() { super(ForecastScenarioView, false); }

    static when(condition: boolean) { return new QueryWhen<ScenariosForItem, ForecastScenarioView, Parameters>(ScenariosForItem, condition); }
}
