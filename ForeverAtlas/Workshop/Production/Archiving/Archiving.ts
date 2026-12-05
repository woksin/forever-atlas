// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface IArchiveProductionPlan {
    planId?: Guid;
    workspaceId?: Guid;
}

export class ArchiveProductionPlan extends Command<IArchiveProductionPlan> implements IArchiveProductionPlan {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Archiving');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Archiving.ArchiveProductionPlan', 'Workshop', 'Production', 'Archiving');
    readonly route = '/api/workshop/production/archiving';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('planId', Guid, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];

    constructor() { super(Object, false); }

    get requestParameters(): string[] { return []; }

    #planId!: Guid;
    get planId(): Guid { return this.#planId; }
    set planId(value: Guid) { this.#planId = value; this.propertyChanged('planId'); }
    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }

    static use() { return useCommand<ArchiveProductionPlan, IArchiveProductionPlan>(ArchiveProductionPlan); }
}
