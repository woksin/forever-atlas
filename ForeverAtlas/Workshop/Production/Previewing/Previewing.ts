// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { QueryFor } from '@cratis/arc/queries';
import { useQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { PlanSnapshot } from '../PlanSnapshot';

export class PlanPreview {
    @field(PlanSnapshot)
    snapshot!: PlanSnapshot;
    @field(String)
    fingerprint!: string;
}

export interface PreviewProductionPlanParameters {
    workspaceId: Guid;
    recipeId: number;
    quantity: number;
    marketKey: string;
    crafterId?: Guid;
}

export class PreviewProductionPlan extends QueryFor<PlanPreview[], PreviewProductionPlanParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Previewing');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Previewing.PlanPreview', 'Workshop', 'Production', 'Previewing');
    readonly route = '/api/workshop/production/previewing/preview-production-plan';
    readonly queryName = 'ForeverAtlas.Workshop.Production.Previewing.PlanPreview.PreviewProductionPlan';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: PlanPreview[] = [];
    readonly parameterDescriptors = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('recipeId', Number, false),
        new ParameterDescriptor('quantity', Number, false),
        new ParameterDescriptor('marketKey', String, false),
        new ParameterDescriptor('crafterId', Guid, false),
    ];

    workspaceId!: Guid;
    recipeId!: number;
    quantity!: number;
    marketKey!: string;
    crafterId?: Guid;

    constructor() { super(PlanPreview, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'recipeId', 'quantity', 'marketKey']; }

    static use(args?: PreviewProductionPlanParameters) {
        return useQuery<PlanPreview[], PreviewProductionPlan, PreviewProductionPlanParameters>(PreviewProductionPlan, args);
    }
}

export interface PreviewSavedPlanParameters {
    workspaceId: Guid;
    planId: Guid;
    revision: Guid;
}

export class PreviewSavedPlan extends QueryFor<PlanPreview[], PreviewSavedPlanParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Previewing');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Previewing.PlanPreview', 'Workshop', 'Production', 'Previewing');
    readonly route = '/api/workshop/production/previewing/preview-saved-plan';
    readonly queryName = 'ForeverAtlas.Workshop.Production.Previewing.PlanPreview.PreviewSavedPlan';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: PlanPreview[] = [];
    readonly parameterDescriptors = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('planId', Guid, false),
        new ParameterDescriptor('revision', Guid, false),
    ];

    workspaceId!: Guid;
    planId!: Guid;
    revision!: Guid;

    constructor() { super(PlanPreview, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'planId', 'revision']; }

    static use(args?: PreviewSavedPlanParameters) {
        return useQuery<PlanPreview[], PreviewSavedPlan, PreviewSavedPlanParameters>(PreviewSavedPlan, args);
    }
}
