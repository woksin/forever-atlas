import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { List, ListItem, ListItemText, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RareSightingsInWorkspace } from './SightingQuery';
import { sightingText } from './sightingText';

export const SightingsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = RareSightingsInWorkspace.use({ workspaceId });
    const format = useMessageFormat();
    const text = useTranslation(sightingText);
    return (
        <QueryState {...query} isEmpty={query.data.length === 0} emptyMessage={text.empty}>
            <Typography color='text.secondary'>{text.respawnUnknown}</Typography>
            <List>
                {query.data.map(({ characterId, characterName, sighting }) => (
                    <ListItem key={JSON.stringify([characterId, sighting.name, sighting.zone, sighting.classification])}>
                        <ListItemText primary={`${sighting.name} · ${text[sighting.classification]}`}
                            secondary={format.fill(text.lastSeen, { character: characterName, zone: sighting.zone, time: format.instant(sighting.at) })} />
                    </ListItem>
                ))}
            </List>
        </QueryState>
    );
};
