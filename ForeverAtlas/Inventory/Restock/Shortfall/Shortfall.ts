// Hand-written in generated Arc proxy style.
import { ObservableQueryFor, QueryResultWithState } from '@cratis/arc/queries';
import { ObservableQueryWhen, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { ConsumableNeedRow } from '../Substitutions/needContract';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';

export class RestockSection {
    @field(String) location!: string;
    @field(String) knowledge!: string;
    @field(Number) completeness?: SectionCompleteness;
    @field(Date) observedAt?: Date;
}

export class RestockDays {
    @field(Number) minimum!: number;
    @field(Number) maximum!: number;
}

export class RestockConsumption {
    @field(Number) sampleCount!: number;
    @field(Number) excludedCount!: number;
    @field(Number) minimumPerWeek?: number;
    @field(Number) maximumPerWeek?: number;
    @field(RestockDays) targetDays?: RestockDays;
    @field(RestockDays) observedDays?: RestockDays;
}

export class CombatLogMeasuredUse {
    @field(Number) count!: number;
    @field(Date) measuredAt!: Date;
    @field(String) instance!: string;
}

export class RestockLine {
    @field(Number) itemId!: number;
    @field(String) itemName!: string;
    @field(String) note?: string;
    @field(Number) targetQuantity!: number;
    @field(Number) bagQuantity?: number;
    @field(Number) bankQuantity?: number;
    @field(Number) observedQuantity?: number;
    @field(Number) shortfall?: number;
    @field(String) state!: string;
    @field(RestockConsumption) consumption?: RestockConsumption;
    @field(CombatLogMeasuredUse) measuredUse?: CombatLogMeasuredUse;
    @field(Boolean) isAuthored!: boolean;
}

export class RestockBagRoom {
    @field(Number) generalFree?: number;
    @field(Number) specialtyFree?: number;
    @field(Date) observedAt?: Date;
}

export class RestockCharacter {
    @field(ConsumableNeedRow, true) substitutions?: ConsumableNeedRow[];
    @field(Guid) characterId!: Guid;
    @field(String) characterName!: string;
    @field(Boolean) isDemo!: boolean;
    @field(RestockSection) bags!: RestockSection;
    @field(RestockSection) bank!: RestockSection;
    @field(Boolean) isStale!: boolean;
    @field(Date) savedAt!: Date;
    @field(RestockLine, true) lines!: RestockLine[];
    @field(Number) shortCount!: number;
    @field(Number) unknownCount!: number;
    @field(Date) nextRaidAt?: Date;
    @field(String) nextRaidName?: string;
    @field(RestockBagRoom) bagRoom?: RestockBagRoom;
}

export class RestockOverview {
    @field(Guid) workspaceId!: Guid;
    @field(RestockCharacter, true) characters!: RestockCharacter[];
}

interface RestockInWorkspaceParameters { workspaceId: Guid }

export class RestockInWorkspace extends ObservableQueryFor<RestockOverview[], RestockInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Inventory', 'Restock', 'Shortfall');
    static readonly part = new PartIdentity('ForeverAtlas.Inventory.Restock.Shortfall.RestockOverview', 'Inventory', 'Restock', 'Shortfall');
    readonly route = '/api/inventory/restock/shortfall/restock-in-workspace';
    readonly queryName = 'ForeverAtlas.Inventory.Restock.Shortfall.RestockOverview.RestockInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: RestockOverview[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() { super(RestockOverview, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args?: RestockInWorkspaceParameters): [QueryResultWithState<RestockOverview[]>] {
        const [result] = useObservableQuery<RestockOverview[], RestockInWorkspace, RestockInWorkspaceParameters>(RestockInWorkspace, args);
        return [result];
    }

    static when(condition: boolean): ObservableQueryWhen<RestockInWorkspace, RestockOverview[], RestockInWorkspaceParameters> {
        return new ObservableQueryWhen<RestockInWorkspace, RestockOverview[], RestockInWorkspaceParameters>(RestockInWorkspace, condition);
    }
}
