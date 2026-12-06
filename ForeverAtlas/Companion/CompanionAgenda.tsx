// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Box, Stack, Typography } from '@mui/material';
import { agendaText } from '../Agenda/agendaText';
import { formatUntil, type AgendaItem } from '../Agenda/agendaItems';
import { useAgendaItems } from '../Agenda/useAgendaItems';
import { QueryState } from '../Design/QueryState';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { companionText } from './companionText';

const isTimedDueItem = (item: AgendaItem): item is AgendaItem & { at: Date } =>
    !!item.at && Number.isFinite(item.at.getTime()) && item.state !== 'unknown' && item.state !== 'stale' && item.type !== 'goldGoal';

export const CompanionAgenda = ({ workspaceId, now }: { workspaceId: Guid; now: Date }) => {
    const text = useTranslation(companionText);
    const { until, states } = useTranslation(agendaText);
    const characters = useCharacterNames(workspaceId.toString());
    const { items, timers, reminders, mail, tradeWindows } = useAgendaItems(workspaceId, now);
    const sources = [timers, reminders, mail, tradeWindows];
    const next = items.filter(isTimedDueItem).sort((a, b) => a.at.getTime() - b.at.getTime()).slice(0, 3);

    return <Stack component='section' aria-labelledby='strip-due' spacing={0.5}>
        <Typography id='strip-due' component='h2' variant='h6'>{text.due}</Typography>
        <QueryState isAuthorized={sources.every(query => query.isAuthorized)}
            isSuccess={sources.every(query => query.isSuccess || query.isPerforming)}
            isPerforming={sources.some(query => query.isPerforming)} hasData={next.length > 0}
            isEmpty={next.length === 0} emptyMessage={text.noDue}>
            <Box component='ol' sx={{ m: 0, pl: 3 }}>
                {next.map(item => <Box component='li' key={item.key} sx={{ mb: 0.5 }}>
                    <Typography sx={{ fontWeight: 600 }}>{item.title}</Typography>
                    <Typography variant='body2' color='text.secondary'>
                        {characters.nameOf(item.characterId)} · {formatUntil(item.at, now, until)}
                        {item.state === 'inferred' && ` · ${states.inferred}`}
                        {(item.type === 'mail' || item.type === 'tradeWindow') && ` · ${text.estimated}`}
                    </Typography>
                </Box>)}
            </Box>
        </QueryState>
    </Stack>;
};
