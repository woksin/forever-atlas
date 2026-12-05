// Hand-written Arc proxy until the generated slice can be verified.
import { QueryFor } from '@cratis/arc/queries';
import { useQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

class GatheringItem {
    @field(Number) itemId!: number;
    @field(Number) quantity!: number;
}

export class GatheringNodeReceipt {
    @field(String) id!: string;
    @field(String) kind!: 'herb' | 'ore' | 'skinning';
    @field(String) nodeName?: string;
    @field(String) zone!: string;
    @field(Number) mapId?: number;
    @field(Number) x?: number;
    @field(Number) y?: number;
    @field(Date) at!: Date;
    @field(GatheringItem, true) items!: GatheringItem[];
}

class GatheringReceiptView {
    @field(String) characterName!: string;
    @field(GatheringNodeReceipt) receipt!: GatheringNodeReceipt;
    @field(Guid) sessionId?: Guid;
    @field(Date) sessionStartedAt?: Date;
}

class GatheringSpot {
    @field(Number) mapId!: number;
    @field(Number) x!: number;
    @field(Number) y!: number;
    @field(Number) receipts!: number;
}

class GatheringZone {
    @field(String) zone!: string;
    @field(Number) receipts!: number;
    @field(GatheringSpot, true) spots!: GatheringSpot[];
    @field(GatheringItem, true) yield!: GatheringItem[];
    @field(GatheringReceiptView, true) recent!: GatheringReceiptView[];
}

interface WorkspaceParameters { workspaceId: Guid }

export class GatheringNodesInWorkspace extends QueryFor<GatheringZone[], WorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Farming', 'Gathering', 'Observing');
    static readonly part = new PartIdentity('ForeverAtlas.Farming.Gathering.Observing.GatheringZone', 'Farming', 'Gathering', 'Observing');
    readonly route = '/api/farming/gathering/observing/gathering-nodes-in-workspace';
    readonly queryName = 'ForeverAtlas.Farming.Gathering.Observing.GatheringZone.GatheringNodesInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: GatheringZone[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() { super(GatheringZone, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: WorkspaceParameters) {
        return useQuery<GatheringZone[], GatheringNodesInWorkspace, WorkspaceParameters>(GatheringNodesInWorkspace, args);
    }
}
