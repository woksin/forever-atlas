// Hand-written Arc proxy; replace by regenerating proxies.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class JournalatorTarget {
    @field(Guid) id!: Guid;
    @field(String) name!: string;
    @field(String) region!: string;
    @field(String) ruleset!: string;
}

export class JournalatorPreviewCharacter {
    @field(String) key!: string;
    @field(String) name!: string;
    @field(String) realm!: string;
    @field(Number) sales!: number;
    @field(Number) purchases!: number;
    @field(Number) expirations!: number;
    @field(Number) cancellations!: number;
    @field(Number) postings!: number;
    @field(Number) vendorSales!: number;
    @field(Number) vendorPurchases!: number;
    @field(Date) firstAt!: Date;
    @field(Date) lastAt!: Date;
    @field(Guid) suggestedCharacterId?: Guid;
    @field(JournalatorTarget, true) targets!: JournalatorTarget[];
}

export class JournalatorLogPreview {
    @field(JournalatorPreviewCharacter, true) characters!: JournalatorPreviewCharacter[];
    @field(Number) skippedRows!: number;
    @field(Number) unsupportedSections!: number;
    @field(Boolean) hasArchive!: boolean;
}

export interface IPreviewJournalatorLog {
    workspaceId?: Guid;
    content?: string;
}

export class PreviewJournalatorLog extends Command<IPreviewJournalatorLog, JournalatorLogPreview> implements IPreviewJournalatorLog {
    static readonly sliceLocation = new ArcSliceLocation('Accounts', 'Import.Journalator', 'Previewing');
    static readonly part = new PartIdentity('ForeverAtlas.Accounts.Import.Journalator.Previewing.PreviewJournalatorLog', 'Accounts', 'Import.Journalator', 'Previewing');
    readonly route = '/api/accounts/import/journalator/previewing';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('workspaceId', Guid, false),
        new PropertyDescriptor('content', String, false),
    ];

    constructor() { super(JournalatorLogPreview, false); }

    get requestParameters(): string[] { return []; }

    #workspaceId!: Guid;
    get workspaceId(): Guid { return this.#workspaceId; }
    set workspaceId(value: Guid) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }
    #content!: string;
    get content(): string { return this.#content; }
    set content(value: string) { this.#content = value; this.propertyChanged('content'); }

    static use() { return useCommand<PreviewJournalatorLog, IPreviewJournalatorLog, JournalatorLogPreview>(PreviewJournalatorLog); }
}
