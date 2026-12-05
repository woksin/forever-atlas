// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies (not generated in this change).
import { Command, CommandValidator } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ISetGoldGoal {
    characterId?: Guid;
    dailyMinutes?: number;
    deadline?: Date;
    goalId?: Guid;
    name?: string;
    paceWindowDays?: number;
    targetCopper?: number;
    workspaceId?: Guid;
}

export class SetGoldGoalValidator extends CommandValidator<ISetGoldGoal> {
    constructor() {
        super();
        this.ruleFor(c => c.workspaceId).notNull();
        this.ruleFor(c => c.goalId).notNull();
        this.ruleFor(c => c.name).notEmpty();
        this.ruleFor(c => c.name).maxLength(80);
        this.ruleFor(c => c.targetCopper).inclusiveBetween(1, 100000000000000);
        this.ruleFor(c => c.paceWindowDays).inclusiveBetween(1, 90);
    }
}

export class SetGoldGoal extends Command<ISetGoldGoal> implements ISetGoldGoal {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Goals', 'Gold', 'Setting');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Goals.Gold.Setting.SetGoldGoal', 'Goals', 'Gold', 'Setting');
    readonly route: string = '/api/goals/gold/setting';
    readonly validation: CommandValidator = new SetGoldGoalValidator();
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('characterId', Guid, true),
        new PropertyDescriptor('dailyMinutes', Number, true),
        new PropertyDescriptor('deadline', Date, true),
        new PropertyDescriptor('goalId', Guid, false),
        new PropertyDescriptor('name', String, false),
        new PropertyDescriptor('paceWindowDays', Number, false),
        new PropertyDescriptor('targetCopper', Number, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];

    #characterId?: Guid;
    #dailyMinutes?: number;
    #deadline?: Date;
    #goalId!: Guid;
    #name!: string;
    #paceWindowDays!: number;
    #targetCopper!: number;
    #workspaceId!: Guid;

    constructor() {
        super(Object, false);
    }

    get requestParameters(): string[] {
        return [
        ];
    }

    get characterId(): Guid | undefined {
        return this.#characterId;
    }

    set characterId(value: Guid | undefined) {
        this.#characterId = value;
        this.propertyChanged('characterId');
    }
    get dailyMinutes(): number | undefined {
        return this.#dailyMinutes;
    }

    set dailyMinutes(value: number | undefined) {
        this.#dailyMinutes = value;
        this.propertyChanged('dailyMinutes');
    }
    get deadline(): Date | undefined {
        return this.#deadline;
    }

    set deadline(value: Date | undefined) {
        this.#deadline = value;
        this.propertyChanged('deadline');
    }
    get goalId(): Guid {
        return this.#goalId;
    }

    set goalId(value: Guid) {
        this.#goalId = value;
        this.propertyChanged('goalId');
    }
    get name(): string {
        return this.#name;
    }

    set name(value: string) {
        this.#name = value;
        this.propertyChanged('name');
    }
    get paceWindowDays(): number {
        return this.#paceWindowDays;
    }

    set paceWindowDays(value: number) {
        this.#paceWindowDays = value;
        this.propertyChanged('paceWindowDays');
    }
    get targetCopper(): number {
        return this.#targetCopper;
    }

    set targetCopper(value: number) {
        this.#targetCopper = value;
        this.propertyChanged('targetCopper');
    }
    get workspaceId(): Guid {
        return this.#workspaceId;
    }

    set workspaceId(value: Guid) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: ISetGoldGoal): [SetGoldGoal, SetCommandValues<ISetGoldGoal>, ClearCommandValues] {
        return useCommand<SetGoldGoal, ISetGoldGoal>(SetGoldGoal, initialValues);
    }
}
