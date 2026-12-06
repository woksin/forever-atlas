// Hand-written Arc proxy; replace by regenerating proxies.
import { Command, CommandValidator } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface IImportLootAddon {
    workspaceId?: Guid;
    adapterId?: string;
    content?: string;
}

export class ImportLootAddonValidator extends CommandValidator<IImportLootAddon> {
    constructor() {
        super();
        this.ruleFor(command => command.workspaceId).notNull();
        this.ruleFor(command => command.adapterId).notEmpty();
        this.ruleFor(command => command.content).notEmpty();
        this.ruleFor(command => command.content).maxLength(12582912);
    }
}

export class ImportLootAddon extends Command<IImportLootAddon, LootAddonImportSummary> implements IImportLootAddon {
    static readonly sliceLocation = new ArcSliceLocation('Accounts', 'Import.LootAddons', 'Importing');
    static readonly part = new PartIdentity('ForeverAtlas.Accounts.Import.LootAddons.Importing.ImportLootAddon', 'Accounts', 'Import.LootAddons', 'Importing');
    readonly route = '/api/accounts/import/loot-addons/importing';
    readonly validation = new ImportLootAddonValidator();
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('adapterId', String, false),
        new PropertyDescriptor('content', String, false),
    ];

    constructor() { super(LootAddonImportSummary, false); }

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

    static use(initialValues?: IImportLootAddon): [ImportLootAddon, SetCommandValues<IImportLootAddon>, ClearCommandValues] {
        return useCommand<ImportLootAddon, IImportLootAddon, LootAddonImportSummary>(ImportLootAddon, initialValues);
    }
}

export class LootAddonImportSummary {
    @field(Number) unmatchedReserveRows!: number;
}
