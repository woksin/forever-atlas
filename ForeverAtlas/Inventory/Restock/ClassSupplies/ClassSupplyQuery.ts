import { QueryFor } from '@cratis/arc/queries';
import { useQuery } from '@cratis/arc.react/queries';
import { SliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class UtilitySupply {
    @field(Number) itemId!: number;
    @field(String) kind!: string;
    @field(String) name?: string;
    @field(Number) suggestedTarget?: number;
    @field(Number) bags?: number;
    @field(Number) bank?: number;
}

class SupplyLocation {
    @field(Date) observedAt?: Date;
}

class ClassSupplyStock {
    @field(Guid) workspaceId!: Guid;
    @field(Guid) characterId!: Guid;
    @field(SupplyLocation) bags!: SupplyLocation;
    @field(SupplyLocation) bank!: SupplyLocation;
    @field(UtilitySupply, true) rows!: UtilitySupply[];
}

interface Parameters { workspaceId: Guid; characterId: Guid }

export class ClassSuppliesForCharacter extends QueryFor<ClassSupplyStock, Parameters> {
    static readonly sliceLocation = new SliceLocation('Inventory', 'Restock', 'ClassSupplies');
    static readonly part = new PartIdentity('ForeverAtlas.Inventory.Restock.ClassSupplies.ClassSupplyStock', 'Inventory', 'Restock', 'ClassSupplies');
    readonly route = '/api/inventory/restock/class-supplies/class-supplies-for-character';
    readonly queryName = 'ForeverAtlas.Inventory.Restock.ClassSupplies.ClassSupplyStock.ClassSuppliesForCharacter';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue = {} as ClassSupplyStock;
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false), new ParameterDescriptor('characterId', Guid, false)];

    workspaceId!: Guid;
    characterId!: Guid;

    constructor() { super(ClassSupplyStock, false); }
    get requiredRequestParameters(): string[] { return ['workspaceId', 'characterId']; }

    static use(args: Parameters) {
        return useQuery<ClassSupplyStock, ClassSuppliesForCharacter, Parameters>(ClassSuppliesForCharacter, args);
    }
}
