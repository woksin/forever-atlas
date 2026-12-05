// Hand-written Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class JournalatorCharacterChoice {
    @field(String) sourceKey!: string;
    @field(Guid) characterId!: Guid;
}

export interface IImportJournalatorLog {
    workspaceId?: Guid;
    content?: string;
    choices?: JournalatorCharacterChoice[];
}

export class ImportJournalatorLog extends Command<IImportJournalatorLog> implements IImportJournalatorLog {
    static readonly sliceLocation = new ArcSliceLocation('Accounts', 'Import.Journalator', 'Importing');
    static readonly part = new PartIdentity('ForeverAtlas.Accounts.Import.Journalator.Importing.ImportJournalatorLog', 'Accounts', 'Import.Journalator', 'Importing');
    readonly route = '/api/accounts/import/journalator/importing';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('content', String, false),
        new PropertyDescriptor('choices', JournalatorCharacterChoice, true),
    ];

    constructor() { super(Object, false); }

    get requestParameters(): string[] { return []; }

    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }
    #content!: string;
    get content(): string { return this.#content; }
    set content(value: string) { this.#content = value; this.propertyChanged('content'); }
    #choices!: JournalatorCharacterChoice[];
    get choices(): JournalatorCharacterChoice[] { return this.#choices; }
    set choices(value: JournalatorCharacterChoice[]) { this.#choices = value; this.propertyChanged('choices'); }

    static use() { return useCommand<ImportJournalatorLog, IImportJournalatorLog>(ImportJournalatorLog); }
}
