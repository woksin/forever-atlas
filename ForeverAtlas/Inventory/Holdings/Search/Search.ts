// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Hand-written Arc proxy in the generated style.
import { QueryFor } from '@cratis/arc/queries';
import { QueryWhen, useQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';

export class InventoryRow {
    @field(Guid)
    characterId!: Guid;
    @field(String)
    characterName!: string;
    @field(Number)
    itemId!: number;
    @field(String)
    itemName?: string;
    @field(String)
    location!: string;
    @field(Number)
    quantity!: number;
    @field(Number)
    stacks!: number;
    @field(String)
    knowledge!: string;
    @field(Number)
    completeness!: SectionCompleteness;
    @field(Date)
    observedAt?: Date;
    @field(Boolean)
    isTransferable!: boolean;
    @field(Number)
    vendorSellCopper?: number;
    @field(String, true)
    usedInRecipes!: string[];
    @field(Number)
    buyoutCopper?: number;
    @field(String)
    timeLeft?: string;
    @field(Number)
    boundQuantity!: number;
    @field(Number)
    unboundQuantity!: number;
}

export class InventoryItemOption {
    @field(Number)
    itemId!: number;
    @field(String)
    name?: string;
}

export class ItemTotal {
    @field(Number)
    itemId!: number;
    @field(String)
    itemName?: string;
    @field(Number)
    knownQuantity!: number;
    @field(Number)
    staleQuantity!: number;
    @field(Number)
    equippedQuantity!: number;
    @field(Number)
    transferableQuantity!: number;
    @field(Number)
    reserveQuantity!: number;
    @field(String)
    earmark!: string;
    @field(Number)
    availableAfterReserve!: number;
    @field(Number)
    reserveShortfall!: number;
    @field(Boolean)
    isLowerBound!: boolean;
    @field(Number)
    holderCount!: number;
    @field(Number)
    mailQuantity!: number;
    @field(Number)
    listedQuantity!: number;
    @field(Number)
    mailboxAvailableQuantity!: number;
    @field(Number)
    recoverableListingQuantity!: number;
}

export class LocationStatus {
    @field(Guid)
    characterId!: Guid;
    @field(String)
    characterName!: string;
    @field(String)
    location!: string;
    @field(Number)
    completeness!: SectionCompleteness;
    @field(Date)
    observedAt?: Date;
    @field(String)
    knowledge!: string;
    @field(Number)
    distinctItems!: number;
    @field(String)
    note!: string;
    @field(String)
    source?: string;
}

export class NamedCurrency {
    @field(Number)
    currencyId!: number;
    @field(String)
    name?: string;
    @field(Number)
    quantity!: number;
}

export class CurrencyRow {
    @field(Guid)
    characterId!: Guid;
    @field(String)
    characterName!: string;
    @field(Number)
    copper?: number;
    @field(Number)
    completeness!: SectionCompleteness;
    @field(Date)
    observedAt?: Date;
    @field(String)
    knowledge!: string;
    @field(String)
    source?: string;
    @field(NamedCurrency, true)
    currencies?: NamedCurrency[];
}

export class InventoryOverview {
    @field(Boolean)
    isDemo!: boolean;
    @field(String)
    catalogVersion!: string;
    @field(InventoryRow, true)
    rows!: InventoryRow[];
    @field(ItemTotal, true)
    totals!: ItemTotal[];
    @field(LocationStatus, true)
    locations!: LocationStatus[];
    @field(CurrencyRow, true)
    currencies!: CurrencyRow[];
    @field(Number)
    totalRowCount!: number;
    @field(Number)
    offset!: number;
    @field(Boolean)
    hasHoldings!: boolean;
    @field(InventoryItemOption, true)
    observedItems!: InventoryItemOption[];
}

export interface InventoryForWorkspaceParameters {
    workspaceId: Guid;
    characterId?: Guid;
    location?: string;
    knowledge?: string;
    term?: string;
    view?: string;
    itemId?: number;
    largestFirst?: boolean;
    sortBy?: string;
    descending?: boolean;
    offset: number;
    limit: number;
}

export class InventoryForWorkspace extends QueryFor<InventoryOverview, InventoryForWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Inventory', 'Holdings', 'Search');
    static readonly part = new PartIdentity('ForeverAtlas.Inventory.Holdings.Search.InventoryOverview', 'Inventory', 'Holdings', 'Search');
    readonly route = '/api/inventory/holdings/search/inventory-for-workspace';
    readonly queryName = 'ForeverAtlas.Inventory.Holdings.Search.InventoryOverview.InventoryForWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue = {} as InventoryOverview;
    readonly parameterDescriptors = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('characterId', Guid, false),
        new ParameterDescriptor('location', String, false),
        new ParameterDescriptor('knowledge', String, false),
        new ParameterDescriptor('term', String, false),
        new ParameterDescriptor('view', String, false),
        new ParameterDescriptor('itemId', Number, false),
        new ParameterDescriptor('largestFirst', Boolean, false),
        new ParameterDescriptor('offset', Number, false),
        new ParameterDescriptor('limit', Number, false),
        new ParameterDescriptor('sortBy', String, false),
        new ParameterDescriptor('descending', Boolean, false),
    ];

    workspaceId!: Guid;
    characterId?: Guid;
    location?: string;
    knowledge?: string;
    term?: string;
    view?: string;
    itemId?: number;
    largestFirst?: boolean;
    sortBy?: string;
    descending?: boolean;
    offset!: number;
    limit!: number;

    constructor() { super(InventoryOverview, false); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'offset', 'limit']; }

    static use(args?: InventoryForWorkspaceParameters) {
        return useQuery<InventoryOverview, InventoryForWorkspace, InventoryForWorkspaceParameters>(InventoryForWorkspace, args);
    }

    static when(condition: boolean) {
        return new QueryWhen<InventoryForWorkspace, InventoryOverview, InventoryForWorkspaceParameters>(InventoryForWorkspace, condition);
    }
}
