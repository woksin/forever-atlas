// Hand-written in generated Arc proxy style.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ISetReputationGoal {
    characterId?: Guid;
    faction?: number;
    target?: number;
    workspaceId?: Guid;
}

export class SetReputationGoal extends Command<ISetReputationGoal> implements ISetReputationGoal {
    static readonly sliceLocation = new ArcSliceLocation('Progression', 'Reputation', 'GoalSetting');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Reputation.GoalSetting.SetReputationGoal', 'Progression', 'Reputation', 'GoalSetting');
    readonly route = '/api/progression/reputation/goal-setting';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('characterId', Guid, false),
        new PropertyDescriptor('faction', Number, false),
        new PropertyDescriptor('target', Number, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];
    get requestParameters(): string[] { return []; }
    #characterId?: Guid;
    #faction?: number;
    #target?: number;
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

    get target(): number | undefined { return this.#target; }
    set target(value: number | undefined) {
        this.#target = value;
        this.propertyChanged('target');
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: ISetReputationGoal): [SetReputationGoal, SetCommandValues<ISetReputationGoal>, ClearCommandValues] {
        return useCommand<SetReputationGoal, ISetReputationGoal>(SetReputationGoal, initialValues);
    }
}
