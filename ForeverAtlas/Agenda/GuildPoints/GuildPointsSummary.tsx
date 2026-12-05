import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Link, Stack, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { useNow } from '../useNow';
import { GuildPointLine, guildPointEntryKey, guildPointsExpired } from './GuildPointLine';
import { CurrentGuildPoints } from './Listing/Listing';
import { guildPointsText } from './guildPointsText';

export const GuildPointsSummary = ({ workspaceId, characters }: { workspaceId: Guid; characters: readonly { id: string; name: string }[] }) => {
    const text = useTranslation(guildPointsText);
    const [result] = CurrentGuildPoints.use({ workspaceId });
    const now = useNow();
    const names = new Map(characters.map(character => [character.id, character.name]));
    const rows = result.data.filter(entry => names.has(entry.balance.ownerId.toString()) && !guildPointsExpired(entry, now));
    if (!result.isSuccess || rows.length === 0) return null;

    return <Stack component='section' spacing={0.75}>
        <Typography component='h2' variant='h6'>{text.title}</Typography>
        {rows.map(entry => {
            const id = entry.balance.ownerId.toString();
            return <Stack key={guildPointEntryKey(entry)} direction='row' gap={1} flexWrap='wrap'>
                <Link component={RouterLink} to={`/characters/${id}`} variant='body2'>{names.get(id)}</Link>
                <GuildPointLine entry={entry} now={now} />
            </Stack>;
        })}
    </Stack>;
};
