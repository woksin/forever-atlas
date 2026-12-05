// Hand-written Arc proxy; replace on the next proxy generation.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { PartIdentity, PropertyDescriptor, SliceLocation } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';

export interface RaidPrepItemInput {
    itemId: number;
    itemName?: string;
    requiredQuantity: number;
    characterId?: Guid;
    role?: string;
}

export interface ISaveRaidPrepTemplate {
    workspaceId?: Guid;
    templateId?: Guid;
    name?: string;
    items?: RaidPrepItemInput[];
    manualItems?: string[];
}

export class SaveRaidPrepTemplate extends Command<ISaveRaidPrepTemplate> implements ISaveRaidPrepTemplate {
    static readonly sliceLocation = new SliceLocation('Progression', 'RaidPrep', 'Templates');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.RaidPrep.Templates.SaveRaidPrepTemplate', 'Progression', 'RaidPrep', 'Templates');
    readonly route = '/api/progression/raid-prep/templates';
    readonly treatWarningsAsErrors = false;
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('templateId', Guid, false),
        new PropertyDescriptor('name', String, false),
        new PropertyDescriptor('items', Array, false),
        new PropertyDescriptor('manualItems', Array, false),
    ];
    readonly requestParameters: string[] = [];
    #workspaceId?: Guid;
    #templateId?: Guid;
    #name?: string;
    #items?: RaidPrepItemInput[];
    #manualItems?: string[];

    constructor() {
        super(Object, false);
    }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) {
        this.#workspaceId = value;
        this.propertyChanged('workspaceId');
    }

    get templateId(): Guid | undefined { return this.#templateId; }
    set templateId(value: Guid | undefined) {
        this.#templateId = value;
        this.propertyChanged('templateId');
    }

    get name(): string | undefined { return this.#name; }
    set name(value: string | undefined) {
        this.#name = value;
        this.propertyChanged('name');
    }

    get items(): RaidPrepItemInput[] | undefined { return this.#items; }
    set items(value: RaidPrepItemInput[] | undefined) {
        this.#items = value;
        this.propertyChanged('items');
    }

    get manualItems(): string[] | undefined { return this.#manualItems; }
    set manualItems(value: string[] | undefined) {
        this.#manualItems = value;
        this.propertyChanged('manualItems');
    }

    static use(initialValues?: ISaveRaidPrepTemplate): [SaveRaidPrepTemplate, SetCommandValues<ISaveRaidPrepTemplate>, ClearCommandValues] {
        return useCommand<SaveRaidPrepTemplate, ISaveRaidPrepTemplate>(SaveRaidPrepTemplate, initialValues);
    }
}
