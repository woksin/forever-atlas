import { Guid, field } from '@cratis/fundamentals';

// Contract shared by the existing, hand-written Restock and Raid Prep observable query adapters.
export class ConsumableGroupRow {
    @field(Guid) id!: Guid;
    @field(String) name!: string;
    @field(Number, true) itemIds!: number[];
}

export class ConsumableMemberStock {
    @field(Number) itemId!: number;
    @field(Number) observedQuantity?: number;
}

export class ConsumableNeedRow {
    @field(ConsumableGroupRow) group!: ConsumableGroupRow;
    @field(Number) target!: number;
    @field(ConsumableMemberStock, true) members!: ConsumableMemberStock[];
    @field(Number) observedQuantity?: number;
    @field(Number) shortfall?: number;
    @field(Boolean) stockIsStale!: boolean;
    @field(Date) stockObservedAt?: Date;
    @field(Number) freshUsableQuantity?: number;
}
