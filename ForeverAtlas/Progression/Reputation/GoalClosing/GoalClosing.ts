// Hand-written in generated Arc proxy style.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ICloseReputationGoal {
    characterId?: Guid;
    faction?: number;
    workspaceId?: Guid;
}

export class CloseReputationGoal extends Command<ICloseReputationGoal> implements ICloseReputationGoal {
    static readonly sliceLocation = new ArcSliceLocation('Progression', 'Reputation', 'GoalClosing');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Reputation.GoalClosing.CloseReputationGoal', 'Progression', 'Reputation', 'GoalClosing');
    readonly route = '/api/progression/reputation/goal-closing';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('characterId', Guid, false),
        new PropertyDescriptor('faction', Number, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];
    get requestParameters(): string[] { return []; }
    #characterId?: Guid;
    #faction?: number;
    #workspaceId?: Guid;

    constructor() { super(Object, false); }

    get characterId(): Guid | undefined { return this.#characterId; }
    set characterId(value: Guid | undefined) {
        this.#characterId = value;
        this.propertyChanged('characterId');
    }

    get faction(): number | undefined { return this.#faction; }
    set faction(value: number | undefined) {
        this.#faction = value;
        this.propertyChanged('faction');
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: ICloseReputationGoal): [CloseReputationGoal, SetCommandValues<ICloseReputationGoal>, ClearCommandValues] {
        return useCommand<CloseReputationGoal, ICloseReputationGoal>(CloseReputationGoal, initialValues);
    }
}
