// Hand-written in generated Arc proxy style.
import { Command } from '@cratis/arc/commands';
import { ClearCommandValues, SetCommandValues, useCommand } from '@cratis/arc.react/commands';
import { SliceLocation as ArcSliceLocation, PartIdentity, PropertyDescriptor } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export interface ISetAuctionFeeAssumptions {
    cutBasisPoints?: number;
    depositBasisPoints?: number;
    depositModel?: string;
    flatDepositCopper?: number;
    workspaceId?: Guid;
}

export class SetAuctionFeeAssumptions extends Command<ISetAuctionFeeAssumptions> implements ISetAuctionFeeAssumptions {
    static readonly sliceLocation = new ArcSliceLocation('Market', 'Selling', 'Assumptions');
    static readonly part = new PartIdentity('ForeverAtlas.Market.Selling.Assumptions.SetAuctionFeeAssumptions', 'Market', 'Selling', 'Assumptions');
    readonly route = '/api/market/selling/assumptions';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly propertyDescriptors: PropertyDescriptor[] = [
        new PropertyDescriptor('cutBasisPoints', Number, false),
        new PropertyDescriptor('depositBasisPoints', Number, false),
        new PropertyDescriptor('depositModel', String, false),
        new PropertyDescriptor('flatDepositCopper', Number, false),
        new PropertyDescriptor('workspaceId', Guid, false),
    ];
    get requestParameters(): string[] { return []; }
    #cutBasisPoints?: number;
    #depositBasisPoints?: number;
    #depositModel?: string;
    #flatDepositCopper?: number;
    #workspaceId?: Guid;
    constructor() { super(Object, false); }

    get cutBasisPoints(): number | undefined { return this.#cutBasisPoints; }
    set cutBasisPoints(value: number | undefined) { this.#cutBasisPoints = value; this.propertyChanged('cutBasisPoints'); }

    get depositBasisPoints(): number | undefined { return this.#depositBasisPoints; }
    set depositBasisPoints(value: number | undefined) { this.#depositBasisPoints = value; this.propertyChanged('depositBasisPoints'); }

    get depositModel(): string | undefined { return this.#depositModel; }
    set depositModel(value: string | undefined) { this.#depositModel = value; this.propertyChanged('depositModel'); }

    get flatDepositCopper(): number | undefined { return this.#flatDepositCopper; }
    set flatDepositCopper(value: number | undefined) { this.#flatDepositCopper = value; this.propertyChanged('flatDepositCopper'); }

    get workspaceId(): Guid | undefined { return this.#workspaceId; }
    set workspaceId(value: Guid | undefined) { this.#workspaceId = value; this.propertyChanged('workspaceId'); }

    static use(initialValues?: ISetAuctionFeeAssumptions): [SetAuctionFeeAssumptions, SetCommandValues<ISetAuctionFeeAssumptions>, ClearCommandValues] {
        return useCommand<SetAuctionFeeAssumptions, ISetAuctionFeeAssumptions>(SetAuctionFeeAssumptions, initialValues);
    }
}

export class AuctionFeeAssumptions {
    @field(Number)
    cutBasisPoints!: number;
    @field(String)
    depositModel!: string;
    @field(Number)
    depositBasisPoints!: number;
    @field(Number)
    flatDepositCopper!: number;
}
