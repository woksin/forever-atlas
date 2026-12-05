// Hand-written Arc proxy until the generated slice can be verified.
import { QueryFor } from '@cratis/arc/queries';
import { useQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

export class QuestItemObjective {
    @field(Number) questId!: number;
    @field(String) questTitle!: string;
    @field(Number) objective!: number;
    @field(String) text!: string;
    @field(Number) itemId?: number;
    @field(Number) have?: number;
    @field(Number) need?: number;
    @field(Boolean) finished?: boolean;
}

class AltQuestItemObjective {
    @field(Guid) characterId!: Guid;
    @field(String) characterName!: string;
    @field(Date) observedAt!: Date;
    @field(QuestItemObjective) objective!: QuestItemObjective;
}

class QuestItemBalance {
    @field(Number) itemId!: number;
    @field(Number) required?: number;
    @field(Number) observedHeld?: number;
    @field(Number) shortfall?: number;
}

class QuestItemNeedView {
    @field(AltQuestItemObjective, true) objectives!: AltQuestItemObjective[];
    @field(QuestItemBalance, true) items!: QuestItemBalance[];
}

interface WorkspaceParameters { workspaceId: Guid }

export class QuestItemNeedsInWorkspace extends QueryFor<QuestItemNeedView, WorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Progression', 'Quests', 'ItemNeeds');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Quests.ItemNeeds.QuestItemNeedView', 'Progression', 'Quests', 'ItemNeeds');
    readonly route = '/api/progression/quests/item-needs/quest-item-needs-in-workspace';
    readonly queryName = 'ForeverAtlas.Progression.Quests.ItemNeeds.QuestItemNeedView.QuestItemNeedsInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: QuestItemNeedView = { objectives: [], items: [] };
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() { super(QuestItemNeedView, false); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: WorkspaceParameters) {
        return useQuery<QuestItemNeedView, QuestItemNeedsInWorkspace, WorkspaceParameters>(QuestItemNeedsInWorkspace, args);
    }
}
