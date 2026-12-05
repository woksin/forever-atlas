// Hand-written Arc proxy; replace by regenerating proxies.
import { Command, CommandValidator } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface IPreviewLootAddon {
    workspaceId?: Guid;
    adapterId?: string;
    content?: string;
}

export class PreviewLootAddonValidator extends CommandValidator<IPreviewLootAddon> {
    constructor() {
        super();
        this.ruleFor(command => command.workspaceId).notNull();
        this.ruleFor(command => command.adapterId).notEmpty();
        this.ruleFor(command => command.content).notEmpty();
        this.ruleFor(command => command.content).maxLength(12582912);
    }
}

export class PreviewLootAddon extends Command<IPreviewLootAddon, LootAddonPreview> implements IPreviewLootAddon {
    static readonly sliceLocation = new ArcSliceLocation('Accounts', 'Import.LootAddons', 'Previewing');
    static readonly part = new PartIdentity('ForeverAtlas.Accounts.Import.LootAddons.Previewing.PreviewLootAddon', 'Accounts', 'Import.LootAddons', 'Previewing');
    readonly route = '/api/accounts/import/loot-addons/previewing';
    readonly validation = new PreviewLootAddonValidator();
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('adapterId', String, false),
        new PropertyDescriptor('content', String, false),
    ];

    constructor() { super(LootAddonPreview, false); }

    get requestParameters(): string[] { return []; }

    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }
    #adapterId!: string;
    get adapterId(): string { return this.#adapterId; }
    set adapterId(value: string) { this.#adapterId = value; this.propertyChanged('adapterId'); }
    #content!: string;
    get content(): string { return this.#content; }
    set content(value: string) { this.#content = value; this.propertyChanged('content'); }

    static use(initialValues?: IPreviewLootAddon): [PreviewLootAddon, SetCommandValues<IPreviewLootAddon>, ClearCommandValues] {
        return useCommand<PreviewLootAddon, IPreviewLootAddon, LootAddonPreview>(PreviewLootAddon, initialValues);
    }
}

export class LootAddonPreviewCharacter {
    @field(String) name!: string;
    @field(Number) awards!: number;
    @field(Number) softReserves!: number;
}

export class LootAddonPreview {
    @field(String) schemaVersion!: string;
    @field(Number) fileBytes!: number;
    @field(Number) unmatchedReserveRows!: number;
    @field(LootAddonPreviewCharacter, true) characters!: LootAddonPreviewCharacter[];
}
