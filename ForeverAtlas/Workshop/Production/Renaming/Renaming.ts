// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface IRenameProductionPlan {
    planId?: Guid;
    workspaceId?: Guid;
    name?: string;
}

export class RenameProductionPlan extends Command<IRenameProductionPlan> implements IRenameProductionPlan {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Renaming');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Renaming.RenameProductionPlan', 'Workshop', 'Production', 'Renaming');
    readonly route = '/api/workshop/production/renaming';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('planId', Guid, false),
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('name', String, false),
    ];

    constructor() { super(Object, false); }

    get requestParameters(): string[] { return []; }

    #planId!: Guid;
    get planId(): Guid { return this.#planId; }
    set planId(value: Guid) { this.#planId = value; this.propertyChanged('planId'); }
    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }
    #name!: string;
    get name(): string { return this.#name; }
    set name(value: string) { this.#name = value; this.propertyChanged('name'); }

    static use() { return useCommand<RenameProductionPlan, IRenameProductionPlan>(RenameProductionPlan); }
}
