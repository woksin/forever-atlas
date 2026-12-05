// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { QueryFor } from '@cratis/arc/queries';
import { useQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class PlanHoldingHint {
    @field(Number)
    itemId!: number;
    @field(Number)
    observedQuantity!: number;
    @field(Number)
    staleQuantity!: number;
}

export interface HoldingsForSavedPlanParameters {
    workspaceId: Guid;
    planId: Guid;
    revision: Guid;
}

export class HoldingsForSavedPlan extends QueryFor<PlanHoldingHint[], HoldingsForSavedPlanParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Workshop', 'Production', 'Observing');
    static readonly part = new PartIdentity('ForeverAtlas.Workshop.Production.Observing.PlanHoldingHint', 'Workshop', 'Production', 'Observing');
    readonly route = '/api/workshop/production/observing/holdings-for-saved-plan';
    readonly queryName = 'ForeverAtlas.Workshop.Production.Observing.PlanHoldingHint.HoldingsForSavedPlan';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: PlanHoldingHint[] = [];
    readonly parameterDescriptors = [
        new ParameterDescriptor('workspaceId', Guid, false),
        new ParameterDescriptor('planId', Guid, false),
        new ParameterDescriptor('revision', Guid, false),
    ];

    workspaceId!: Guid;
    planId!: Guid;
    revision!: Guid;

    constructor() { super(PlanHoldingHint, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId', 'planId', 'revision']; }

    static use(args?: HoldingsForSavedPlanParameters) {
        return useQuery<PlanHoldingHint[], HoldingsForSavedPlan, HoldingsForSavedPlanParameters>(HoldingsForSavedPlan, args);
    }
}
