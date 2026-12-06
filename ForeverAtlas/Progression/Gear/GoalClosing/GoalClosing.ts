// Hand-written in generated Arc proxy style.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ICloseGearUpgradeGoal {
    characterId?: Guid;
    reason?: number;
    slot?: number;
    workspaceId?: Guid;
}

export class CloseGearUpgradeGoal extends Command<ICloseGearUpgradeGoal> implements ICloseGearUpgradeGoal {
    static readonly sliceLocation = new ArcSliceLocation('Progression', 'Gear', 'GoalClosing');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Gear.GoalClosing.CloseGearUpgradeGoal', 'Progression', 'Gear', 'GoalClosing');
    readonly route = '/api/progression/gear/goal-closing';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('characterId', Guid, false),
        new PropertyDescriptor('reason', Number, false),
        new PropertyDescriptor('slot', Number, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];
    get requestParameters(): string[] { return []; }
    #characterId?: Guid;
    #reason?: number;
    #slot?: number;
    #workspaceId?: Guid;

    constructor() { super(Object, false); }

    get characterId(): Guid | undefined { return this.#characterId; }
    set characterId(value: Guid | undefined) {
        this.#characterId = value;
        this.propertyChanged('characterId');
    }

    get reason(): number | undefined { return this.#reason; }
    set reason(value: number | undefined) {
        this.#reason = value;
        this.propertyChanged('reason');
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

    static use(initialValues?: ICloseGearUpgradeGoal): [CloseGearUpgradeGoal, SetCommandValues<ICloseGearUpgradeGoal>, ClearCommandValues] {
        return useCommand<CloseGearUpgradeGoal, ICloseGearUpgradeGoal>(CloseGearUpgradeGoal, initialValues);
    }
}
