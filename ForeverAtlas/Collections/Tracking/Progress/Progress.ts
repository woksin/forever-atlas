// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { ObservableQueryFor, QueryResultWithState, Sorting } from '@cratis/arc/queries';
import { SetSorting, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface CollectionProgressInWorkspaceParameters {
    workspaceId: Guid;
}

export class CollectionProgressInWorkspace extends ObservableQueryFor<CollectionProgress[], CollectionProgressInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Collections', 'Tracking', 'Progress');
    static readonly part = new PartIdentity('ForeverAtlas.Collections.Tracking.Progress.CollectionProgress', 'Collections', 'Tracking', 'Progress');
    readonly route = '/api/collections/tracking/progress/collection-progress-in-workspace';
    readonly queryName = 'ForeverAtlas.Collections.Tracking.Progress.CollectionProgress.CollectionProgressInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: CollectionProgress[] = [];

    constructor() {
        super(CollectionProgress, true);
    }

    get requiredRequestParameters(): string[] {
        return ['workspaceId'];
    }

    readonly parameterDescriptors: ParameterDescriptor[] = [
        new ParameterDescriptor('workspaceId', Guid, false),
    ];

    workspaceId!: Guid;

    static use(args?: CollectionProgressInWorkspaceParameters, sorting?: Sorting): [QueryResultWithState<CollectionProgress[]>, SetSorting] {
        return useObservableQuery<CollectionProgress[], CollectionProgressInWorkspace, CollectionProgressInWorkspaceParameters>(CollectionProgressInWorkspace, args, sorting);
    }
}

export class CollectibleEvidence {
    @field(String)
    kind!: string;
    @field(Number, true)
    ids!: number[];
    @field(Boolean)
    isComplete!: boolean;
    @field(Date)
    observedAt?: Date;
}

export class KnownCollectible {
    @field(String)
    kind!: string;
    @field(Number)
    id!: number;
    @field(String)
    name!: string;
}

export class CollectionSection {
    @field(String)
    kind!: string;
    @field(String, true)
    observed!: string[];
    @field(Number)
    catalogCount?: number;
    @field(Number)
    catalogObservedCount?: number;
    @field(String, true)
    notObserved!: string[];
}

export class ReputationNext {
    @field(String)
    label!: string;
    @field(Number)
    remaining!: number;
}

export class VendorNext {
    @field(Number)
    itemId!: number;
    @field(String)
    name?: string;
    @field(String)
    vendor!: string;
    @field(String)
    zone!: string;
    @field(Number)
    priceCopper!: number;
    @field(Date)
    observedAt!: Date;
}

export class CollectionProgress {
    @field(Guid)
    characterId?: Guid;
    @field(String)
    character?: string;
    @field(String)
    accountAlias?: string;
    @field(String)
    ruleset?: string;
    @field(Boolean)
    isDemo!: boolean;
    @field(CollectionSection, true)
    sections!: CollectionSection[];
    @field(CollectibleEvidence, true)
    collectibleEvidence!: CollectibleEvidence[];
    @field(KnownCollectible, true)
    knownCollectibles!: KnownCollectible[];
    @field(ReputationNext, true)
    reputations!: ReputationNext[];
    @field(VendorNext, true)
    vendors!: VendorNext[];
}
