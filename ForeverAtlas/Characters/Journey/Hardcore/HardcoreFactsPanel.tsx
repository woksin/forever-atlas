// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Typography } from '@mui/material';
import type { ReactNode } from 'react';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatPlayed } from '../../../Progression/Leveling/formatPlayed';
import { levelingText } from '../../../Progression/Leveling/levelingText';
import { PlayedTimeForCharacter } from '../../../Progression/Leveling/PlayedTime/PlayedTime';
import type { CharacterDetail } from '../../Roster/Detail/Detail';
import { hardcoreText } from './hardcoreText';

interface Props {
    characterId: Guid;
    workspaceId: Guid;
    identity: Pick<CharacterDetail, 'level' | 'clientBuild'>;
    children: ReactNode;
}

export const HardcoreFactsPanel = ({ characterId, workspaceId, identity, children }: Props) => {
    const text = useTranslation(hardcoreText);
    const { played } = useTranslation(levelingText);
    const format = useMessageFormat();
    const [result] = PlayedTimeForCharacter.use({ workspaceId, characterId });
    const snapshots = result.data.find(row => row.id.toString() === characterId.toString() && row.workspaceId.toString() === workspaceId.toString())?.snapshots ?? [];
    const latest = [...snapshots].reverse().find(snapshot => snapshot.totalPlayedSeconds != null);
    const { level, clientBuild } = identity;
    const active = clientBuild?.hardcoreActive;
    return <Box component='section' sx={{ display: 'grid', gap: 0.5 }}>
        <Typography component='h3' variant='subtitle1'>{text.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.notice}</Typography>
        <Typography variant='body2'>{format.fill(text.flag, { value: active == null ? text.unknown : active ? text.active : text.inactive })}
            {active != null && clientBuild?.observedAt && ` · ${formatRelative(clientBuild.observedAt, undefined, format.locale)}`}
        </Typography>
        <Typography variant='body2'>{format.fill(text.level, { value: level ?? text.unknown })}</Typography>
        <QueryState {...result}>
            <Typography variant='body2'>{format.fill(text.playedTime, { value: formatPlayed(latest?.totalPlayedSeconds, played) })}
                {latest?.at && ` · ${formatRelative(latest.at, undefined, format.locale)}`}
            </Typography>
        </QueryState>
        {children}
    </Box>;
};
