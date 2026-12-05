// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Typography } from '@mui/material';
import { DeathDescription } from '../../../Characters/Deaths/DeathDescription';
import { DeathsForCharacter } from '../../../Characters/Deaths/Observing/Observing';
import { deathLogText } from '../../../Characters/Deaths/deathLogText';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';

type Props = { workspaceId: string; characterId: string; startedAt: Date | string; endedAt: Date | string };

export const SessionDeathSummary = ({ workspaceId, characterId, startedAt, endedAt }: Props) => {
    const text = useTranslation(deathLogText);
    const { fill, instant } = useMessageFormat();
    const [result] = DeathsForCharacter.use({ workspaceId: Guid.parse(workspaceId), characterId: Guid.parse(characterId) });
    const from = new Date(startedAt).getTime();
    const through = new Date(endedAt).getTime();
    const deaths = (result.data[0]?.records ?? []).filter(death => {
        const at = new Date(death.at).getTime();
        return at >= from && at <= through;
    });

    return (
        <Box>
            <Typography component='h3' variant='subtitle1'>{text.sessionTitle}</Typography>
            <Typography variant='caption' color='text.secondary'>{text.sessionNote}</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!deaths.length} emptyMessage={text.noSessionRecords}>
                <Typography variant='body2'>{fill(text.retained, { count: deaths.length })}</Typography>
                <Box component='ul' sx={{ my: 0, pl: 2.5 }}>
                    {deaths.map(death => <Typography component='li' variant='body2' key={death.recordId}>
                        {instant(death.at)} · <DeathDescription death={death} />
                    </Typography>)}
                </Box>
            </QueryState>
        </Box>
    );
};
