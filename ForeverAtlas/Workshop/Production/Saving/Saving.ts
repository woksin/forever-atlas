// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface ISaveProductionPlan {
    workspaceId?: Guid;
    name?: string;
    recipeId?: number;
    quantity?: number;
    marketKey?: string;
    crafterId?: Guid | undefined;
    fingerprint?: string;
}

export class SaveProductionPlan extends Command<ISaveProductionPlan, Guid> implements ISaveProductionPlan {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Saving');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Saving.SaveProductionPlan', 'Workshop', 'Production', 'Saving');
    readonly route = '/api/workshop/production/saving';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('name', String, false),
        new PropertyDescriptor('recipeId', Number, false),
        new PropertyDescriptor('quantity', Number, false),
        new PropertyDescriptor('marketKey', String, false),
        new PropertyDescriptor('crafterId', Guid, false),
        new PropertyDescriptor('fingerprint', String, false),
    ];

    constructor() { super(Guid, false); }

    get requestParameters(): string[] { return []; }

    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }
    #name!: string;
    get name(): string { return this.#name; }
    set name(value: string) { this.#name = value; this.propertyChanged('name'); }
    #recipeId!: number;
    get recipeId(): number { return this.#recipeId; }
    set recipeId(value: number) { this.#recipeId = value; this.propertyChanged('recipeId'); }
    #quantity!: number;
    get quantity(): number { return this.#quantity; }
    set quantity(value: number) { this.#quantity = value; this.propertyChanged('quantity'); }
    #marketKey!: string;
    get marketKey(): string { return this.#marketKey; }
    set marketKey(value: string) { this.#marketKey = value; this.propertyChanged('marketKey'); }
    #crafterId: Guid | undefined;
    get crafterId(): Guid | undefined { return this.#crafterId; }
    set crafterId(value: Guid | undefined) { this.#crafterId = value; this.propertyChanged('crafterId'); }
    #fingerprint!: string;
    get fingerprint(): string { return this.#fingerprint; }
    set fingerprint(value: string) { this.#fingerprint = value; this.propertyChanged('fingerprint'); }

    static use() { return useCommand<SaveProductionPlan, ISaveProductionPlan, Guid>(SaveProductionPlan); }
}
