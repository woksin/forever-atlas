// Hand-written Arc proxy.
import { Command } from '@cratis/arc/commands';
import { useCommand } from '@cratis/arc.react/commands';
import { PartIdentity, PropertyDescriptor, SliceLocation } from '@cratis/arc/reflection';
import { Guid } from '@cratis/fundamentals';
import { BasketItem } from '../PriceBasketEvents';
import { MissingDataPolicy } from '../MissingDataPolicy';

interface Input {
    basketId?: Guid;
    name?: string;
    items?: BasketItem[];
    basePeriodStart?: Date;
    basePeriodEnd?: Date;
    policy?: MissingDataPolicy;
}

export class DefinePriceBasket extends Command<Input> implements Input {
    static readonly sliceLocation = new SliceLocation('Forecasting', 'Index.PriceBaskets', 'Defining');
    static readonly part = new PartIdentity('ForeverAtlas.Forecasting.Index.PriceBaskets.Defining.DefinePriceBasket', 'Forecasting', 'Index.PriceBaskets', 'Defining');
    readonly route = '/api/forecasting/index/price-baskets/defining';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly requestParameters: string[] = [];
    readonly propertyDescriptors = [
        new PropertyDescriptor('basketId', Guid, false), new PropertyDescriptor('name', String, false), new PropertyDescriptor('items', Array, false),
        new PropertyDescriptor('basePeriodStart', Date, false), new PropertyDescriptor('basePeriodEnd', Date, false), new PropertyDescriptor('policy', Number, false),
    ];
    #values: Input = {};

    constructor() { super(Object, false); }

    get basketId() { return this.#values.basketId; }
    set basketId(value) { this.#values.basketId = value; this.propertyChanged('basketId'); }
    get name() { return this.#values.name; }
    set name(value) { this.#values.name = value; this.propertyChanged('name'); }
    get items() { return this.#values.items; }
    set items(value) { this.#values.items = value; this.propertyChanged('items'); }
    get basePeriodStart() { return this.#values.basePeriodStart; }
    set basePeriodStart(value) { this.#values.basePeriodStart = value; this.propertyChanged('basePeriodStart'); }
    get basePeriodEnd() { return this.#values.basePeriodEnd; }
    set basePeriodEnd(value) { this.#values.basePeriodEnd = value; this.propertyChanged('basePeriodEnd'); }
    get policy() { return this.#values.policy; }
    set policy(value) { this.#values.policy = value; this.propertyChanged('policy'); }

    static use() { return useCommand<DefinePriceBasket, Input>(DefinePriceBasket); }
}
