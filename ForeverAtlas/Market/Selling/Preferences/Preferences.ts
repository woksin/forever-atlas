// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { AuctionFeeAssumptions } from '../Assumptions/Assumptions';

export interface SellPreferencesForWorkspaceParameters {
    workspaceId: Guid;
}

export class SellPreferencesForWorkspace extends ObservableQueryFor<SellPreferences[], SellPreferencesForWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Market', 'Selling', 'Preferences');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Selling.Preferences.SellPreferences', 'Market', 'Selling', 'Preferences');
    readonly route = '/api/market/selling/preferences/sell-preferences-for-workspace';
    readonly queryName = 'ForeverAtlas.Market.Selling.Preferences.SellPreferences.SellPreferencesForWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: SellPreferences[] = [];

    constructor() {
        super(SellPreferences, true);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId'];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
    ];

    workspaceId!: Guid;

    static use(args?: SellPreferencesForWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<SellPreferences[]>, SetSorting] {
        return useObservableQuery<SellPreferences[], SellPreferencesForWorkspace, SellPreferencesForWorkspaceParameters>(SellPreferencesForWorkspace, args, sorting);
    }
}

export class SellThreshold {
    @field(Number)
    maxAgeHours!: number;
    @field(String)
    minimumConfidence!: string;
    @field(Boolean)
    includeFixture!: boolean;
}

export class SellFeeEvidence {
    @field(String)
    market!: string;
    @field(Number)
    cutBasisPoints!: number;
    @field(Number)
    depositCopper?: number;
    @field(String)
    source!: string;
    @field(Date)
    recordedAt!: Date;
}

export class SellVendorEvidence {
    @field(String)
    market!: string;
    @field(Number)
    itemId!: number;
    @field(Number)
    unitCopper!: number;
    @field(String)
    source!: string;
    @field(Date)
    recordedAt!: Date;
}

export class SellPreferences {
    @field(Guid)
    id!: Guid;
    @field(SellThreshold)
    threshold!: SellThreshold;
    @field(Number, true)
    keepItemIds!: number[];
    @field(SellFeeEvidence, true)
    fees!: SellFeeEvidence[];
    @field(SellVendorEvidence, true)
    vendorPrices!: SellVendorEvidence[];
    @field(AuctionFeeAssumptions)
    auctionAssumptions?: AuctionFeeAssumptions;
}
