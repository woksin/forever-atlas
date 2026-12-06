// Hand-written in generated Arc proxy style.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ISetGearUpgradeGoal {
    characterId?: Guid;
    item?: number;
    pathKey?: string;
    slot?: number;
    workspaceId?: Guid;
}

export class SetGearUpgradeGoal extends Command<ISetGearUpgradeGoal> implements ISetGearUpgradeGoal {
    static readonly sliceLocation = new ArcSliceLocation('Progression', 'Gear', 'GoalSetting');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Gear.GoalSetting.SetGearUpgradeGoal', 'Progression', 'Gear', 'GoalSetting');
    readonly route = '/api/progression/gear/goal-setting';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('characterId', Guid, false),
        new PropertyDescriptor('item', Number, false),
        new PropertyDescriptor('pathKey', String, true),
        new PropertyDescriptor('slot', Number, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];
    get requestParameters(): string[] { return []; }
    #characterId?: Guid;
    #item?: number;
    #pathKey?: string;
    #slot?: number;
    #workspaceId?: Guid;

    constructor() { super(Object, false); }

    get characterId(): Guid | undefined { return this.#characterId; }
    set characterId(value: Guid | undefined) {
        this.#characterId = value;
        this.propertyChanged('characterId');
    }

    get item(): number | undefined { return this.#item; }
    set item(value: number | undefined) {
        this.#item = value;
        this.propertyChanged('item');
    }

    get pathKey(): string | undefined { return this.#pathKey; }
    set pathKey(value: string | undefined) {
        this.#pathKey = value;
        this.propertyChanged('pathKey');
    }

    get slot(): number | undefined { return this.#slot; }
    set slot(value: number | undefined) {
        this.#slot = value;
        this.propertyChanged('slot');
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    static use(initialValues?: ISetGearUpgradeGoal): [SetGearUpgradeGoal, SetCommandValues<ISetGearUpgradeGoal>, ClearCommandValues] {
        return useCommand<SetGearUpgradeGoal, ISetGearUpgradeGoal>(SetGearUpgradeGoal, initialValues);
    }
}
