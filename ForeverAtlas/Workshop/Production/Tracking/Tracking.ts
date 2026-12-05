// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ISetProductionPlanStep {
    planId?: Guid;
    workspaceId?: Guid;
    revision?: Guid;
    stepIndex?: number;
    isCompleted?: boolean;
}

export class SetProductionPlanStep extends Command<ISetProductionPlanStep> implements ISetProductionPlanStep {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Tracking');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Tracking.SetProductionPlanStep', 'Workshop', 'Production', 'Tracking');
    readonly route = '/api/workshop/production/tracking';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('planId', Guid, false),
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('revision', Guid, false),
        new PropertyDescriptor('stepIndex', Number, false),
        new PropertyDescriptor('isCompleted', Boolean, false),
    ];

    constructor() { super(Object, false); }

    get requestParameters(): string[] { return []; }

    #planId!: Guid;
    get planId(): Guid { return this.#planId; }
    set planId(value: Guid) { this.#planId = value; this.propertyChanged('planId'); }
    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }
    #revision!: Guid;
    get revision(): Guid { return this.#revision; }
    set revision(value: Guid) { this.#revision = value; this.propertyChanged('revision'); }
    #stepIndex!: number;
    get stepIndex(): number { return this.#stepIndex; }
    set stepIndex(value: number) { this.#stepIndex = value; this.propertyChanged('stepIndex'); }
    #isCompleted!: boolean;
    get isCompleted(): boolean { return this.#isCompleted; }
    set isCompleted(value: boolean) { this.#isCompleted = value; this.propertyChanged('isCompleted'); }

    static use() { return useCommand<SetProductionPlanStep, ISetProductionPlanStep>(SetProductionPlanStep); }
}
