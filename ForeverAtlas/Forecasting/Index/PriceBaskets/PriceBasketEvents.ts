// Hand-written Arc proxy.
import { field } from '@cratis/fundamentals';

export class BasketItem {
    @field(String) item!: string;
    @field(Number) weight!: number;
}
