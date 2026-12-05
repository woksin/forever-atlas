// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies (not generated in this change).
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface HourlyCapInWorkspaceParameters {
    workspaceId: Guid;
}

export class HourlyCapInWorkspace extends ObservableQueryFor<InstanceHourlyCap[], HourlyCapInWorkspaceParameters> {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Agenda', 'Instances', 'Tracking');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Agenda.Instances.Tracking.InstanceHourlyCap', 'Agenda', 'Instances', 'Tracking');
    readonly route: string = '/api/agenda/instances/tracking/hourly-cap-in-workspace';
    readonly queryName: string = 'ForeverAtlas.Agenda.Instances.Tracking.InstanceHourlyCap.HourlyCapInWorkspace';
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly defaultValue: InstanceHourlyCap[] = [];

    constructor() {
        super(InstanceHourlyCap, true);
    }

    get requiredRequestParameters(): string[] {
        return [
            'workspaceId',
        ];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
    ];

    workspaceId!: Guid;

    static use(args?: HourlyCapInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<InstanceHourlyCap[]>, SetSorting] {
        return useObservableQuery<InstanceHourlyCap[], HourlyCapInWorkspace, HourlyCapInWorkspaceParameters>(HourlyCapInWorkspace, args, sorting);
    }
}

export class LoggedInstanceEntry {
    @field(Guid)
    characterId!: Guid;
    @field(String)
    instance!: string;
    @field(Date)
    enteredAt!: Date;
}

export class InstanceHourlyCap {
    @field(Guid)
    workspaceId!: Guid;
    @field(Number)
    capPerHour!: number;
    @field(Boolean)
    isDefaultCap!: boolean;
    @field(Number)
    entriesInLastHour!: number;
    @field(Number)
    remaining!: number;
    @field(Date)
    nextSlotAt?: Date;
    @field(LoggedInstanceEntry, true)
    entriesInWindow!: LoggedInstanceEntry[];
}
