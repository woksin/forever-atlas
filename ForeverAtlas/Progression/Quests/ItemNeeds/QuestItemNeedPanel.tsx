import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { List, ListItem, ListItemText, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { QuestItemNeedsInWorkspace } from './QuestItemNeedQuery';
import { questItemNeedText } from './questItemNeedText';

export const QuestItemNeedPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = QuestItemNeedsInWorkspace.use({ workspaceId });
    const text = useTranslation(questItemNeedText);
    const format = useMessageFormat();
    const count = (value?: number) => value == null ? text.unknown : format.number(value);
    const item = (id: number) => format.fill(text.item, { id });
    return <>
        <Typography variant='h6'>{text.title}</Typography>
        <QueryState {...query} isEmpty={!query.data.objectives?.length} emptyMessage={text.empty}>
            <List>
                {query.data.items?.map(row => <ListItem key={row.itemId}>
                    <ListItemText primary={item(row.itemId)} secondary={format.fill(text.balance, {
                        required: count(row.required), held: count(row.observedHeld), shortfall: count(row.shortfall),
                    })} />
                </ListItem>)}
                {query.data.objectives?.map(({ characterId, characterName, observedAt, objective }) =>
                    <ListItem key={`${characterId}:${objective.questId}:${objective.objective}`}>
                        <ListItemText primary={`${objective.questTitle} · ${objective.text}`} secondary={format.fill(text.objective, {
                            character: characterName, item: objective.itemId == null ? text.itemUnknown : item(objective.itemId),
                            have: count(objective.have), need: count(objective.need), at: format.instant(observedAt),
                            status: objective.finished == null ? text.unknown : objective.finished ? text.finished : text.unfinished,
                        })} />
                    </ListItem>)}
            </List>
        </QueryState>
    </>;
};
