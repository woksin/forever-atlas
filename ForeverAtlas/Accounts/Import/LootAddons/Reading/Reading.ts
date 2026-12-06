// Hand-written Arc proxy; replace by regenerating proxies.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class LootAddonEntry {
    @field(String) recordId!: string;
    @field(String) source!: string;
    @field(Number) itemId!: number;
    @field(String) date?: string;
    @field(String) instance?: string;
    @field(String) response?: string;
    @field(Boolean) isSoftReserve!: boolean;
}

export class CharacterLootAddonHistory {
    @field(Guid) id!: Guid;
    @field(Guid) workspaceId!: Guid;
    @field(LootAddonEntry, true) entries!: LootAddonEntry[];
}

export class LootAddonItemLinks {
    @field(Guid) characterId!: Guid;
    @field(Guid) workspaceId!: Guid;
    @field(Number, true) itemIds!: number[];
}

interface LootAddonHistoryForCharacterParameters {
    workspaceId: Guid;
    characterId: Guid;
}

interface LootAddonItemsInWorkspaceParameters {
    workspaceId: Guid;
}

export class LootAddonHistoryForCharacter extends ObservableQueryFor<CharacterLootAddonHistory[], LootAddonHistoryForCharacterParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Accounts', 'Import.LootAddons', 'Reading');
    static readonly part = new PartIdentity('ForeverAtlas.Accounts.Import.LootAddons.Reading.CharacterLootAddonHistory', 'Accounts', 'Import.LootAddons', 'Reading');
    readonly route = '/api/accounts/import/loot-addons/reading/loot-addon-history-for-character';
    readonly queryName = 'ForeverAtlas.Accounts.Import.LootAddons.Reading.CharacterLootAddonHistory.LootAddonHistoryForCharacter';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: CharacterLootAddonHistory[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('characterId', Guid, false)];

    workspaceId!: Guid;
    characterId!: Guid;

    constructor() { super(CharacterLootAddonHistory, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'characterId']; }

    static use(args: LootAddonHistoryForCharacterParameters, sorting?: Sorting): [QueryResultWithState<CharacterLootAddonHistory[]>, SetSorting] {
        return useObservableQuery<CharacterLootAddonHistory[], LootAddonHistoryForCharacter, LootAddonHistoryForCharacterParameters>(LootAddonHistoryForCharacter, args, sorting);
    }
}

export class LootAddonItemsInWorkspace extends ObservableQueryFor<LootAddonItemLinks[], LootAddonItemsInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Accounts', 'Import.LootAddons', 'Reading');
    static readonly part = new PartIdentity('ForeverAtlas.Accounts.Import.LootAddons.Reading.CharacterLootAddonHistory', 'Accounts', 'Import.LootAddons', 'Reading');
    readonly route = '/api/accounts/import/loot-addons/reading/loot-addon-items-in-workspace';
    readonly queryName = 'ForeverAtlas.Accounts.Import.LootAddons.Reading.CharacterLootAddonHistory.LootAddonItemsInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: LootAddonItemLinks[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() { super(LootAddonItemLinks, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: LootAddonItemsInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<LootAddonItemLinks[]>, SetSorting] {
        return useObservableQuery<LootAddonItemLinks[], LootAddonItemsInWorkspace, LootAddonItemsInWorkspaceParameters>(LootAddonItemsInWorkspace, args, sorting);
    }
}
