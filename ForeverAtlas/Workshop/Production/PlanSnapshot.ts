// Hand-written stand-in in the shape of the generated Arc proxy; replace by regenerating proxies.
import { Guid, field } from '@cratis/fundamentals';
import { ProductionPlan } from './Plan/Plan';

export class PlanInputs {
    @field(Number)
    recipeId!: number;
    @field(Number)
    quantity!: number;
    @field(String)
    marketKey!: string;
    @field(Guid)
    crafterId?: Guid;
}

export class PlanReagent {
    @field(Number)
    itemId!: number;
    @field(String)
    name!: string;
    @field(Number)
    quantity!: number;
}

export class PlanSnapshot {
    @field(PlanInputs)
    inputs!: PlanInputs;
    @field(Number)
    outputItemId?: number;
    @field(String)
    outputName!: string;
    @field(Number)
    outputQuantity?: number;
    @field(String)
    catalogVersion!: string;
    @field(ProductionPlan)
    plan!: ProductionPlan;
    @field(PlanReagent, true)
    reagents!: PlanReagent[];
}
