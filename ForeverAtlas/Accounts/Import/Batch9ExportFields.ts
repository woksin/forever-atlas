import { Fields, field } from '@cratis/fundamentals';
import { QuestItemObjective } from '../../Progression/Quests/ItemNeeds/QuestItemNeedQuery';
import { ExportedSections } from './AccountExport';

class ExportedQuestItemNeeds {
    @field(Number) version!: number;
    @field(Date) observedAt!: Date;
    @field(QuestItemObjective, true) rows!: QuestItemObjective[];
}

// Keep evidence through preview/confirmation until the AccountExport proxy is regenerated.
export function registerBatch9ExportFields() {
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'questItemNeeds')) {
        Fields.addFieldToType(ExportedSections, 'questItemNeeds', ExportedQuestItemNeeds, false, [], []);
    }
}
