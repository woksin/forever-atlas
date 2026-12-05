// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { ObservableQueryFor } from '@cratis/arc/queries';
import { useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { PlanSnapshot } from '../PlanSnapshot';

export class SavedPlan {
    @field(Guid)
    id!: Guid;
    @field(Guid)
    workspaceId!: Guid;
    @field(String)
    name!: string;
    @field(PlanSnapshot)
    snapshot!: PlanSnapshot;
    @field(Guid)
    revision!: Guid;
    @field(String)
    fingerprint!: string;
    @field(Number, true)
    completedSteps!: number[];
    @field(Date)
    snapshotAt!: Date;
    @field(Boolean)
    isArchived!: boolean;
    @field(Boolean)
    isRestored!: boolean;
}

export interface SavedPlansInWorkspaceParameters {
    workspaceId: Guid;
}

export class SavedPlansInWorkspace extends ObservableQueryFor<SavedPlan[], SavedPlansInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Listing');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Listing.SavedPlan', 'Workshop', 'Production', 'Listing');
    readonly route = '/api/workshop/production/listing/saved-plans-in-workspace';
    readonly queryName = 'ForeverAtlas.Workshop.Production.Listing.SavedPlan.SavedPlansInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: SavedPlan[] = [];
    readonly parameterDescriptors = [
        new ParameterDescriptor('workspaceId', Guid, false),
    ];

    workspaceId!: Guid;

    constructor() { super(SavedPlan, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args?: SavedPlansInWorkspaceParameters) {
        return useObservableQuery<SavedPlan[], SavedPlansInWorkspace, SavedPlansInWorkspaceParameters>(SavedPlansInWorkspace, args);
    }
}

export interface SavedPlanInWorkspaceParameters {
    workspaceId: Guid;
    planId: Guid;
}

export class SavedPlanInWorkspace extends ObservableQueryFor<SavedPlan[], SavedPlanInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Listing');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Listing.SavedPlan', 'Workshop', 'Production', 'Listing');
    readonly route = '/api/workshop/production/listing/saved-plan-in-workspace';
    readonly queryName = 'ForeverAtlas.Workshop.Production.Listing.SavedPlan.SavedPlanInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: SavedPlan[] = [];
    readonly parameterDescriptors = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('planId', Guid, false),
    ];

    workspaceId!: Guid;
    planId!: Guid;

    constructor() { super(SavedPlan, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'planId']; }

    static use(args?: SavedPlanInWorkspaceParameters) {
        return useObservableQuery<SavedPlan[], SavedPlanInWorkspace, SavedPlanInWorkspaceParameters>(SavedPlanInWorkspace, args);
    }
}
