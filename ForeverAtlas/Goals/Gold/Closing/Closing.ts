// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies (not generated in this change).
import { Command, CommandValidator } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ICloseGoldGoal {
    goalId?: Guid;
    workspaceId?: Guid;
}

export class CloseGoldGoalValidator extends CommandValidator<ICloseGoldGoal> {
    constructor() {
        super();
        this.ruleFor(c => c.workspaceId).notNull();
        this.ruleFor(c => c.goalId).notNull();
    }
}

export class CloseGoldGoal extends Command<ICloseGoldGoal> implements ICloseGoldGoal {
    static readonly sliceLocation: ArcSliceLocation = /*#__PURE__*/ new ArcSliceLocation('Goals', 'Gold', 'Closing');
    static readonly part: PartIdentity = /*#__PURE__*/ new PartIdentity('ForeverAtlas.Goals.Gold.Closing.CloseGoldGoal', 'Goals', 'Gold', 'Closing');
    readonly route: string = '/api/goals/gold/closing';
    readonly validation: CommandValidator = new CloseGoldGoalValidator();
    readonly treatWarningsAsErrors: boolean = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('goalId', Guid, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];

    #goalId!: Guid;
    #workspaceId!: Guid;

    constructor() {
        super(Object, false);
    }

    get requestParameters(): string[] {
        return [
        ];
    }

    get goalId(): Guid {
        return this.#goalId;
    }

    set goalId(value: Guid) {
        this.#goalId = value;
        this.propertyChanged('goalId');
    }
    get workspaceId(): Guid {
        return this.#workspaceId;
    }

    set workspaceId(value: Guid) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: ICloseGoldGoal): [CloseGoldGoal, SetCommandValues<ICloseGoldGoal>, ClearCommandValues] {
        return useCommand<CloseGoldGoal, ICloseGoldGoal>(CloseGoldGoal, initialValues);
    }
}
