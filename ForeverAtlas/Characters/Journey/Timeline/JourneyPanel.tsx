// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useMemo, useState } from 'react';
import { Alert, Box, Chip, Paper, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { formatInstant } from '../../../Farming/money';
import { JourneyMoment, JourneyMomentKind } from '../JourneyMoment';
import { JourneyForCharacter } from './Timeline';
import { JourneyImport } from './JourneyImport';
import { formatDuration, timeToLevel } from './journeyStats';

type Filter = 'all' | 'levels' | 'deaths' | 'firsts';

const filters: { value: Filter; label: string; kinds?: JourneyMomentKind[] }[] = [
    { value: 'all', label: 'Everything' },
    { value: 'levels', label: 'Levels', kinds: [JourneyMomentKind.levelReached] },
    { value: 'deaths', label: 'Deaths', kinds: [JourneyMomentKind.died] },
    { value: 'firsts', label: 'Firsts', kinds: [JourneyMomentKind.zoneFirstVisited, JourneyMomentKind.subZoneFirstVisited, JourneyMomentKind.bossKilled, JourneyMomentKind.questTurnedIn] },
];

export const describeMoment = (moment: JourneyMoment): string => {
    switch (moment.kind) {
        case JourneyMomentKind.levelReached: return `Reached level ${moment.number}`;
        case JourneyMomentKind.died: {
            if (moment.subject) return `Killed by ${moment.subject}${moment.number ? ` (level ${moment.number})` : ''}`;
            return moment.detail ? `Died to ${moment.detail.toLowerCase()}` : 'Died';
        }
        case JourneyMomentKind.zoneFirstVisited: return `First visit to ${moment.subject}`;
        case JourneyMomentKind.subZoneFirstVisited: return `Discovered ${moment.subject}`;
        case JourneyMomentKind.questTurnedIn: return `Turned in ${moment.subject}`;
        case JourneyMomentKind.bossKilled: return `Killed ${moment.subject}`;
        default: return 'Moment';
    }
};

type Props = { characterId: string; workspaceId: string; isDemo: boolean };

export const JourneyPanel = ({ characterId, workspaceId, isDemo }: Props) => {
    const [result] = JourneyForCharacter.use({ id: Guid.parse(characterId) });
    const [filter, setFilter] = useState<Filter>('all');
    const headingId = useId();
    const moments = useMemo(() => result.data?.moments ?? [], [result.data]);
    const durations = useMemo(() => timeToLevel(moments), [moments]);
    const kinds = filters.find(item => item.value === filter)?.kinds;
    const shown = useMemo(
        () => moments.filter(moment => !kinds || kinds.includes(moment.kind)).slice().reverse(),
        [moments, kinds],
    );
    const deaths = moments.filter(moment => moment.kind === JourneyMomentKind.died).length;
    const highest = moments.reduce((level, moment) => moment.kind === JourneyMomentKind.levelReached ? Math.max(level, moment.number ?? 0) : level, 0);

    return (
        <Paper variant='outlined' component='section' aria-labelledby={headingId} sx={{ p: 2, display: 'grid', gap: 1.5 }}>
            <Typography id={headingId} variant='h2' component='h2'>Journey</Typography>
            <JourneyImport characterId={characterId} workspaceId={workspaceId} isDemo={isDemo} />
            {moments.length === 0 ? (
                <Typography color='text.secondary'>No journey yet. Import this character&rsquo;s AutoBiographer file to see levels, deaths and firsts.</Typography>
            ) : (
                <>
                    <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }} aria-label='Journey totals'>
                        <Chip label={`Highest level seen: ${highest || 'none'}`} />
                        <Chip label={`Deaths: ${deaths}`} />
                        <Chip label={`Moments: ${moments.length}`} />
                    </Box>
                    {durations.length > 0 && (
                        <Box>
                            <Typography variant='subtitle1'>Time to level</Typography>
                            <Box component='ul' aria-label='Time to level' sx={{ m: 0, pl: 2, columnWidth: 160 }}>
                                {durations.map(item => <li key={item.level}>Level {item.level}: {formatDuration(item.seconds)}</li>)}
                            </Box>
                            <Typography variant='body2' color='text.secondary'>Measured from the game timestamps of consecutive level-ups, including time spent offline.</Typography>
                        </Box>
                    )}
                    <Box role='group' aria-label='Filter journey' sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                        {filters.map(item => (
                            <Chip
                                key={item.value}
                                label={item.label}
                                clickable
                                color={filter === item.value ? 'primary' : 'default'}
                                aria-pressed={filter === item.value}
                                onClick={() => setFilter(item.value)}
                            />
                        ))}
                    </Box>
                    {shown.length === 0 ? <Alert severity='info'>Nothing of this kind in the journey.</Alert> : (
                        <Box component='ol' aria-label='Journey timeline' sx={{ listStyle: 'none', m: 0, p: 0, display: 'grid', gap: 0.5 }}>
                            {shown.map(moment => (
                                <Box component='li' key={moment.key} sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                                    <Typography variant='body2' color='text.secondary' sx={{ minWidth: 150 }}>{formatInstant(moment.occurredAt)}</Typography>
                                    <Typography variant='body2'>{describeMoment(moment)}</Typography>
                                </Box>
                            ))}
                        </Box>
                    )}
                </>
            )}
        </Paper>
    );
};
