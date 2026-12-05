// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies (not generated in this change).
import { Command, CommandValidator } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ILogInstanceEntry {
    characterId?: Guid;
    enteredAt?: Date;
    instance?: string;
    workspaceId?: Guid;
}

export class LogInstanceEntryValidator extends CommandValidator<ILogInstanceEntry> {
    constructor() {
        super();
        this.ruleFor(c => c.instance).notEmpty();
        this.ruleFor(c => c.instance).maxLength(96);
        this.ruleFor(c => c.workspaceId).notNull();
    }
}

export class LogInstanceEntry extends Command<ILogInstanceEntry> implements ILogInstanceEntry {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Agenda', 'Instances', 'Logging');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Agenda.Instances.Logging.LogInstanceEntry', 'Agenda', 'Instances', 'Logging');
    readonly route: string = '/api/agenda/instances/logging';
    readonly validation: CommandValidator = new LogInstanceEntryValidator();
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('characterId', Guid, false),
        new PropertyDescriptor('enteredAt', Date, false),
        new PropertyDescriptor('instance', String, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];

    #characterId!: Guid;
    #enteredAt!: Date;
    #instance!: string;
    #workspaceId!: Guid;

    constructor() {
        super(Object, false);
    }

    get requestParameters(): string[] {
        return [
        ];
    }

    get characterId(): Guid {
        return this.#characterId;
    }

    set characterId(value: Guid) {
        this.#characterId = value;
        this.propertyChanged('characterId');
    }
    get enteredAt(): Date {
        return this.#enteredAt;
    }

    set enteredAt(value: Date) {
        this.#enteredAt = value;
        this.propertyChanged('enteredAt');
    }
    get instance(): string {
        return this.#instance;
    }

    set instance(value: string) {
        this.#instance = value;
        this.propertyChanged('instance');
    }
    get workspaceId(): Guid {
        return this.#workspaceId;
    }

    set workspaceId(value: Guid) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: ILogInstanceEntry): [LogInstanceEntry, SetCommandValues<ILogInstanceEntry>, ClearCommandValues] {
        return useCommand<LogInstanceEntry, ILogInstanceEntry>(LogInstanceEntry, initialValues);
    }
}
