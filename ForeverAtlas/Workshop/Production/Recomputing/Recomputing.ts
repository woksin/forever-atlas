// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface IRecomputeProductionPlan {
    planId?: Guid;
    workspaceId?: Guid;
    revision?: Guid;
    fingerprint?: string;
}

export class RecomputeProductionPlan extends Command<IRecomputeProductionPlan> implements IRecomputeProductionPlan {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Recomputing');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Recomputing.RecomputeProductionPlan', 'Workshop', 'Production', 'Recomputing');
    readonly route = '/api/workshop/production/recomputing';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('planId', Guid, false),
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('revision', Guid, false),
        new PropertyDescriptor('fingerprint', String, false),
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
    #fingerprint!: string;
    get fingerprint(): string { return this.#fingerprint; }
    set fingerprint(value: string) { this.#fingerprint = value; this.propertyChanged('fingerprint'); }

    static use() { return useCommand<RecomputeProductionPlan, IRecomputeProductionPlan>(RecomputeProductionPlan); }
}
