// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Chip, Paper, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText, type CharactersText } from '../../charactersText';
import { JourneyMoment, JourneyMomentKind } from '../JourneyMoment';
import { JourneyForCharacter } from './Timeline';
import { JourneyImport } from './JourneyImport';
import { formatDuration, timeToLevel } from './journeyStats';

type Filter = 'all' | 'levels' | 'deaths' | 'firsts';

const filters: { value: Filter; label: 'filterAll' | 'filterLevels' | 'filterDeaths' | 'filterFirsts'; kinds?: JourneyMomentKind[] }[] = [
    { value: 'all', label: 'filterAll' },
    { value: 'levels', label: 'filterLevels', kinds: [JourneyMomentKind.levelReached] },
    { value: 'deaths', label: 'filterDeaths', kinds: [JourneyMomentKind.died] },
    { value: 'firsts', label: 'filterFirsts', kinds: [JourneyMomentKind.zoneFirstVisited, JourneyMomentKind.subZoneFirstVisited, JourneyMomentKind.bossKilled, JourneyMomentKind.questTurnedIn] },
];

/** Describes a moment; callers outside a component (the recap) get the English wording unless they pass a catalog section. */
export const describeMoment = (moment: JourneyMoment, text: CharactersText['journey'] = charactersText.forLocale('en').journey): string => {
    const fill = (template: string, values: Record<string, string | number | null | undefined>) =>
        template.replace(/\{(\w+)\}/g, (_, name: string) => String(values[name] ?? ''));
    switch (moment.kind) {
        case JourneyMomentKind.levelReached: return fill(text.reachedLevel, { level: moment.number });
        case JourneyMomentKind.died: {
            if (moment.subject) return fill(moment.number ? text.killedByLevel : text.killedBy, { subject: moment.subject, level: moment.number });
            return moment.detail ? fill(text.diedTo, { cause: moment.detail.toLowerCase() }) : text.died;
        }
        case JourneyMomentKind.zoneFirstVisited: return fill(text.firstVisit, { subject: moment.subject });
        case JourneyMomentKind.subZoneFirstVisited: return fill(text.discovered, { subject: moment.subject });
        case JourneyMomentKind.questTurnedIn: return fill(text.turnedIn, { subject: moment.subject });
        case JourneyMomentKind.bossKilled: return fill(text.killed, { subject: moment.subject });
        default: return text.moment;
    }
};

type Props = { characterId: string; workspaceId: string; isDemo: boolean };

export const JourneyPanel = ({ characterId, workspaceId, isDemo }: Props) => {
    const { journey: text } = useTranslation(charactersText);
    const format = useMessageFormat();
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
        <Paper variant='outlined' component='section' aria-labelledby={headingId} sx={{ p: { xs: 1.5, sm: 2 }, display: 'grid', gap: 1.5 }}>
            <Typography id={headingId} variant='h2' component='h2'>{text.title}</Typography>
            <JourneyImport characterId={characterId} workspaceId={workspaceId} isDemo={isDemo} />
            {moments.length === 0 ? (
                <Typography color='text.secondary'>{text.empty}</Typography>
            ) : (
                <>
                    <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }} aria-label={text.totals}>
                        <Chip label={format.fill(text.highest, { level: highest || text.none })} />
                        <Chip label={format.fill(text.deaths, { count: deaths })} />
                        <Chip label={format.fill(text.moments, { count: moments.length })} />
                    </Box>
                    {durations.length > 0 && (
                        <Box>
                            <Typography variant='subtitle1'>{text.timeToLevel}</Typography>
                            <Box component='ul' aria-label={text.timeToLevel} sx={{ m: 0, pl: 2, columnWidth: 160 }}>
                                {durations.map(item => <li key={item.level}>{format.fill(text.levelDuration, { level: item.level, duration: formatDuration(item.seconds, text, format) })}</li>)}
                            </Box>
                            <Typography variant='body2' color='text.secondary'>{text.timeToLevelNote}</Typography>
                        </Box>
                    )}
                    <Box role='group' aria-label={text.filterLabel} sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                        {filters.map(item => (
                            <Chip
                                key={item.value}
                                label={text[item.label]}
                                clickable
                                color={filter === item.value ? 'primary' : 'default'}
                                aria-pressed={filter === item.value}
                                onClick={() => setFilter(item.value)}
                            />
                        ))}
                    </Box>
                    {shown.length === 0 ? <Alert severity='info'>{text.nothingOfKind}</Alert> : (
                        <Box component='ol' aria-label={text.timeline} sx={{ listStyle: 'none', m: 0, p: 0, display: 'grid', gap: 0.5 }}>
                            {shown.map(moment => (
                                <Box component='li' key={moment.key} sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                                    <Typography variant='body2' color='text.secondary' sx={{ minWidth: { sm: 150 } }}>{format.instant(moment.occurredAt)}</Typography>
                                    <Typography variant='body2'>{describeMoment(moment, text)}</Typography>
                                </Box>
                            ))}
                        </Box>
                    )}
                </>
            )}
        </Paper>
    );
};
