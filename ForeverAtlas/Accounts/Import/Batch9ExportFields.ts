import { Fields, field } from '@cratis/fundamentals';
import { GatheringNodeReceipt } from '../../Farming/Gathering/Observing/GatheringNodeQuery';
import { QuestRewardOffer } from '../../Progression/Quests/RewardChoices/QuestRewardQuery';
import { QuestItemObjective } from '../../Progression/Quests/ItemNeeds/QuestItemNeedQuery';
import { ExportedSections } from './AccountExport';

class ExportedQuestItemNeeds {
    @field(Number) version!: number;
    @field(Date) observedAt!: Date;
    @field(QuestItemObjective, true) rows!: QuestItemObjective[];
}

class ExportedGatheringNodes {
    @field(Number) version!: number;
    @field(Date) observedAt!: Date;
    @field(GatheringNodeReceipt, true) rows!: GatheringNodeReceipt[];
}

class ExportedQuestRewardOffers {
    @field(Number) version!: number;
    @field(Date) observedAt!: Date;
    @field(QuestRewardOffer, true) rows!: QuestRewardOffer[];
}

// Keep evidence through preview/confirmation until the AccountExport proxy is regenerated.
export function registerBatch9ExportFields() {
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'gatheringNodes')) {
        Fields.addFieldToType(ExportedSections, 'gatheringNodes', ExportedGatheringNodes, false, [], []);
    }
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'questRewardOffers')) {
        Fields.addFieldToType(ExportedSections, 'questRewardOffers', ExportedQuestRewardOffers, false, [], []);
    }
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'questItemNeeds')) {
        Fields.addFieldToType(ExportedSections, 'questItemNeeds', ExportedQuestItemNeeds, false, [], []);
    }
}
