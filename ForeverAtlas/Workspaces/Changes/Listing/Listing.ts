// Hand-written in generated Arc proxy style.
import { ObservableQueryFor, QueryResultWithState } from '@cratis/arc/queries';
import { ObservableQueryWhen, useObservableQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';
import { RecentChangeKind } from '../RecentChangeKind';
import { UndoAvailability } from '../UndoAvailability';

export class RecentChangeRow {
    @field(Number) id!: number;
    @field(Guid) workspaceId!: Guid;
    @field(Date) at!: Date;
    @field(Number) kind!: RecentChangeKind;
    @field(Guid) goalId?: Guid;
    @field(String) goalName?: string;
    @field(String) priorGoalName?: string;
    @field(Number) goalCount!: number;
    @field(Guid) ownerId?: Guid;
    @field(Number) itemId?: number;
    @field(Number) undo!: UndoAvailability;
    @field(Number) undoOf?: number;
    @field(Guid) correlationId?: Guid;
    @field(Guid) streamId?: Guid;
    @field(String) label?: string;
    @field(Guid) otherCharacterId?: Guid;
    @field(Number) pinnedSection?: number;
}

interface RecentChangesInWorkspaceParameters { workspaceId: Guid }

export class RecentChangesInWorkspace extends ObservableQueryFor<RecentChangeRow[], RecentChangesInWorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Workspaces', 'Changes', 'Listing');
    static readonly part = new PartIdentity('ForeverAtlas.Workspaces.Changes.Listing.RecentChangeRow', 'Workspaces', 'Changes', 'Listing');
    readonly route = '/api/workspaces/changes/listing/recent-changes-in-workspace';
    readonly queryName = 'ForeverAtlas.Workspaces.Changes.Listing.RecentChangeRow.RecentChangesInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: RecentChangeRow[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() { super(RecentChangeRow, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args?: RecentChangesInWorkspaceParameters): [QueryResultWithState<RecentChangeRow[]>] {
        const [result] = useObservableQuery<RecentChangeRow[], RecentChangesInWorkspace, RecentChangesInWorkspaceParameters>(RecentChangesInWorkspace, args);
        return [result];
    }

    static when(condition: boolean): ObservableQueryWhen<RecentChangesInWorkspace, RecentChangeRow[], RecentChangesInWorkspaceParameters> {
        return new ObservableQueryWhen<RecentChangesInWorkspace, RecentChangeRow[], RecentChangesInWorkspaceParameters>(RecentChangesInWorkspace, condition);
    }
}
