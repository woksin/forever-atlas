// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies (not generated in this change).
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { PlayWindow } from '../PlayWindow';

export interface ISetPlayWindows {
    workspaceId?: Guid;
    windows?: PlayWindow[];
}

export class SetPlayWindows extends Command<ISetPlayWindows> implements ISetPlayWindows {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Agenda', 'PlayWindows', 'Setting');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Agenda.PlayWindows.Setting.SetPlayWindows', 'Agenda', 'PlayWindows', 'Setting');
    readonly route: string = '/api/agenda/play-windows/setting';
    readonly treatWarningsAsErrors: boolean = false;
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('windows', Array, false),
    ];
    readonly requestParameters: string[] = [];
    #workspaceId?: Guid;
    #windows?: PlayWindow[];

    constructor() {
        super(Object, false);
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    get windows(): PlayWindow[] | undefined { return this.#windows; }
    set windows(value: PlayWindow[] | undefined) {
        this.#windows = value;
        this.propertyChanged('windows');
    }

    static use(initialValues?: ISetPlayWindows): [SetPlayWindows, SetCommandValues<ISetPlayWindows>, ClearCommandValues] {
        return useCommand<SetPlayWindows, ISetPlayWindows>(SetPlayWindows, initialValues);
    }
}

export interface PlayWindowsInWorkspaceParameters {
    workspaceId: Guid;
}

export class PlayWindowsInWorkspace extends ObservableQueryFor<PlayWindowAvailability[], PlayWindowsInWorkspaceParameters> {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Agenda', 'PlayWindows', 'Setting');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Agenda.PlayWindows.Setting.PlayWindowAvailability', 'Agenda', 'PlayWindows', 'Setting');
    readonly route: string = '/api/agenda/play-windows/setting/play-windows-in-workspace';
    readonly queryName: string = 'ForeverAtlas.Agenda.PlayWindows.Setting.PlayWindowAvailability.PlayWindowsInWorkspace';
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly defaultValue: PlayWindowAvailability[] = [];

    constructor() {
        super(PlayWindowAvailability, true);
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

    static use(args?: PlayWindowsInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<PlayWindowAvailability[]>, SetSorting] {
        return useObservableQuery<PlayWindowAvailability[], PlayWindowsInWorkspace, PlayWindowsInWorkspaceParameters>(PlayWindowsInWorkspace, args, sorting);
    }
}

export class PlayWindowAvailability {
    @field(Guid)
    id!: Guid;
    @field(PlayWindow, true)
    windows!: PlayWindow[];
    @field(Date)
    setAt!: Date;
}
