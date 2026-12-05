// Hand-written Arc proxy until the generated slice can be verified.
import { QueryFor } from '@cratis/arc/queries';
import { useQuery } from '@cratis/arc.react/queries';
import { SliceLocation as ArcSliceLocation, ParameterDescriptor, PartIdentity } from '@cratis/arc/reflection';
import { Guid, field } from '@cratis/fundamentals';

class QuestRewardChoice {
    @field(Number) index!: number;
    @field(Number) itemId?: number;
    @field(Number) quantity?: number;
    @field(Number) vendorUnitCopper?: number;
    @field(Number) bindType?: number;
}

export class QuestRewardOffer {
    @field(String) id!: string;
    @field(Number) questId!: number;
    @field(String) questTitle!: string;
    @field(Date) at!: Date;
    @field(QuestRewardChoice, true) choices!: QuestRewardChoice[];
}

class RewardPrice {
    @field(Number) copper!: number;
    @field(Date) evidenceAt!: Date;
    @field(Date) receiptAt?: Date;
}

class RewardChoiceValue {
    @field(QuestRewardChoice) choice!: QuestRewardChoice;
    @field(Number) vendorCopper?: number;
    @field(RewardPrice) market?: RewardPrice;
    @field(RewardPrice) disenchant?: RewardPrice;
}

class RewardOfferValue {
    @field(String) id!: string;
    @field(Number) questId!: number;
    @field(String) questTitle!: string;
    @field(Date) at!: Date;
    @field(RewardChoiceValue, true) choices!: RewardChoiceValue[];
}

class QuestRewardValues {
    @field(Guid) characterId!: Guid;
    @field(String) characterName!: string;
    @field(RewardOfferValue, true) offers!: RewardOfferValue[];
}

interface WorkspaceParameters { workspaceId: Guid }

export class QuestRewardValuesInWorkspace extends QueryFor<QuestRewardValues[], WorkspaceParameters> {
    static readonly sliceLocation = new ArcSliceLocation('Progression', 'Quests', 'RewardChoices');
    static readonly part = new PartIdentity('ForeverAtlas.Progression.Quests.RewardChoices.QuestRewardValues', 'Progression', 'Quests', 'RewardChoices');
    readonly route = '/api/progression/quests/reward-choices/quest-reward-values-in-workspace';
    readonly queryName = 'ForeverAtlas.Progression.Quests.RewardChoices.QuestRewardValues.QuestRewardValuesInWorkspace';
    readonly treatWarningsAsErrors = false;
    readonly roles: string[] = [];
    readonly defaultValue: QuestRewardValues[] = [];
    readonly parameterDescriptors = [new ParameterDescriptor('workspaceId', Guid, false)];

    workspaceId!: Guid;

    constructor() { super(QuestRewardValues, true); }

    get requiredRequestParameters(): string[] { return ['workspaceId']; }

    static use(args: WorkspaceParameters) {
        return useQuery<QuestRewardValues[], QuestRewardValuesInWorkspace, WorkspaceParameters>(QuestRewardValuesInWorkspace, args);
    }
}
