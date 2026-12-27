import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { QuestItemNeedsInWorkspace } from './ItemNeeds';
import { questItemNeedText } from './questItemNeedText';
import '../Quests.css';

export const QuestItemNeedPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = QuestItemNeedsInWorkspace.use({ workspaceId });
    const text = useTranslation(questItemNeedText);
    const format = useMessageFormat();
    const count = (value?: number) => value == null ? text.unknown : format.number(value);
    const item = (id: number) => format.fill(text.item, { id });
    return <>
        <h6 className='quests-heading'>{text.title}</h6>
        <QueryState {...query} hasData={query.hasData} isEmpty={!query.data?.objectives?.length} emptyMessage={text.empty}>
            <ul className='quests-primary-list'>
                {query.data?.items?.map(row => <li key={row.itemId} className='quests-list-item'>
                    <span className='quests-primary'>{item(row.itemId)}</span>
                    <span className='quests-secondary'>{format.fill(text.balance, {
                        required: count(row.required), held: count(row.observedHeld), shortfall: count(row.shortfall),
                    })}</span>
                </li>)}
                {query.data?.objectives?.map(({ characterId, characterName, observedAt, objective }) =>
                    <li key={`${characterId}:${objective.questId}:${objective.objective}`} className='quests-list-item'>
                        <span className='quests-primary'>{`${objective.questTitle} · ${objective.text}`}</span>
                        <span className='quests-secondary'>{format.fill(text.objective, {
                            character: characterName, item: objective.itemId == null ? text.itemUnknown : item(objective.itemId),
                            have: count(objective.have), need: count(objective.need), at: format.instant(observedAt),
                            status: objective.finished == null ? text.unknown : objective.finished ? text.finished : text.unfinished,
                        })}</span>
                    </li>)}
            </ul>
        </QueryState>
    </>;
};
