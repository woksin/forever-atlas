// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Stack, Typography } from '@mui/material';
import { useNow } from '../Agenda/useNow';
import { QueryState } from '../Design/QueryState';
import { FarmSessionState } from '../Farming/Sessions/FarmSessionState';
import { SessionsInWorkspace, type FarmSessionView } from '../Farming/Sessions/Journal/Journal';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { companionText } from './companionText';

const SessionTime = ({ session }: { session: FarmSessionView }) => {
    const now = useNow(1000);
    const locale = useLocale()?.formatLocale;
    const until = session.pausedAt ? new Date(session.pausedAt) : now;
    const seconds = Math.max(0, Math.floor((until.getTime() - new Date(session.startedAt).getTime()) / 1000) - session.inactiveSeconds);
    const digits = new Intl.NumberFormat(locale, { minimumIntegerDigits: 2, useGrouping: false });
    const clock = [Math.floor(seconds / 3600), Math.floor(seconds / 60) % 60, seconds % 60].map(value => digits.format(value)).join(':');
    return <Typography role='timer' aria-labelledby='strip-session' variant='h4' sx={{ fontVariantNumeric: 'tabular-nums' }}>{clock}</Typography>;
};

export const CompanionFarmClock = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(companionText);
    const [sessions] = SessionsInWorkspace.use({ workspaceId });
    const characters = useCharacterNames(workspaceId.toString());
    // The journal supplies newest sessions first. Never present a fixture as a running clock.
    const session = sessions.data.find(row => row.workspaceId.toString() === workspaceId.toString() &&
        (row.state === FarmSessionState.active || row.state === FarmSessionState.paused) && !row.isSample);

    return <Stack component='section' aria-labelledby='strip-session' spacing={0.5}>
        <Typography id='strip-session' component='h2' variant='h6'>{text.clock}</Typography>
        <QueryState {...sessions} isEmpty={!session} emptyMessage={text.noSession}>
            {session && <>
                <SessionTime session={session} />
                <Typography variant='body2' color='text.secondary'>
                    {characters.nameOf(session.characterId)}{session.state === FarmSessionState.paused && ` · ${text.paused}`}
                </Typography>
            </>}
        </QueryState>
    </Stack>;
};
