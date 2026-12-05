// Hand-written Arc proxy.
import { field } from '@cratis/fundamentals';

export class BasketItemBasis {
    @field(String) item!: string;
    @field(Boolean) historyFound!: boolean;
    @field(Number) basePriceCopper?: number;
    @field(Number) baseObservations!: number;
}

export class IndexPoint {
    @field(Date) day!: Date;
    @field(Number) value?: number;
    @field(Number) coverage!: number;
    @field(Number) itemsIncluded!: number;
    @field(Number) itemsTotal!: number;
    @field(String, true) missingItems!: string[];
    @field(Number) fullBasketCopper?: number;
}
