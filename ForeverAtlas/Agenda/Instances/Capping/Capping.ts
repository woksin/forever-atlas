// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies (not generated in this change).
import { Command, CommandValidator } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ISetInstanceEntryCap {
    entriesPerHour?: number;
    workspaceId?: Guid;
}

export class SetInstanceEntryCapValidator extends CommandValidator<ISetInstanceEntryCap> {
    constructor() {
        super();
        this.ruleFor(c => c.entriesPerHour).inclusiveBetween(1, 100);
        this.ruleFor(c => c.workspaceId).notNull();
    }
}

export class SetInstanceEntryCap extends Command<ISetInstanceEntryCap> implements ISetInstanceEntryCap {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Agenda', 'Instances', 'Capping');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Agenda.Instances.Capping.SetInstanceEntryCap', 'Agenda', 'Instances', 'Capping');
    readonly route: string = '/api/agenda/instances/capping';
    readonly validation: CommandValidator = new SetInstanceEntryCapValidator();
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('entriesPerHour', Number, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];

    #entriesPerHour!: number;
    #workspaceId!: Guid;

    constructor() {
        super(Object, false);
    }

    get requestParameters(): string[] {
        return [
        ];
    }

    get entriesPerHour(): number {
        return this.#entriesPerHour;
    }

    set entriesPerHour(value: number) {
        this.#entriesPerHour = value;
        this.propertyChanged('entriesPerHour');
    }
    get workspaceId(): Guid {
        return this.#workspaceId;
    }

    set workspaceId(value: Guid) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: ISetInstanceEntryCap): [SetInstanceEntryCap, SetCommandValues<ISetInstanceEntryCap>, ClearCommandValues] {
        return useCommand<SetInstanceEntryCap, ISetInstanceEntryCap>(SetInstanceEntryCap, initialValues);
    }
}
