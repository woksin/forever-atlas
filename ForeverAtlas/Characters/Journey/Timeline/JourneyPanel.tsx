// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useMemo, useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Chip, Paper, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState, type QueryStateProps } from '../../../Design/QueryState';
import { DeathDescription, type DeathRecord } from '../../Deaths/DeathDescription';
import { DeathsForCharacter } from '../../Deaths/Observing/Observing';
import { deathLogText } from '../../Deaths/deathLogText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText, type CharactersText } from '../../charactersText';
import { JourneyMoment, JourneyMomentKind } from '../JourneyMoment';
import { JourneyForCharacter } from './Timeline';
import { JourneyImport } from './JourneyImport';
import { HardcoreFactsPanel } from '../Hardcore/HardcoreFactsPanel';
import type { CharacterDetail } from '../../Roster/Detail/Detail';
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

type TimelineRow = { key: string; at: Date | string; description: ReactNode };

const timelineRows = (moments: JourneyMoment[], records: DeathRecord[], filter: Filter,
    text: CharactersText['journey'], logTitle: string): TimelineRow[] => {
    const kinds = filters.find(item => item.value === filter)?.kinds;
    const rows: TimelineRow[] = moments.filter(moment => !kinds || kinds.includes(moment.kind)).map(moment => ({
        key: `journey:${moment.key}`, at: moment.occurredAt, description: describeMoment(moment, text),
    })).reverse();
    if (!records.length) return rows;

    rows.push(...records.map(death => ({
        key: `atlas:${death.recordId}`, at: death.at, description: <>{logTitle} · <DeathDescription death={death} /></>,
    })));
    return rows.sort((left, right) => new Date(right.at).getTime() - new Date(left.at).getTime());
};

type DeathLogStatusProps = Pick<QueryStateProps, 'isPerforming' | 'hasData' | 'isAuthorized' | 'isSuccess'> & { count: number };

const DeathLogStatus = ({ count, ...query }: DeathLogStatusProps) => {
    const text = useTranslation(deathLogText);
    const { fill } = useMessageFormat();
    return <Box>
        <Typography component='h4' variant='subtitle1'>{text.timelineTitle}</Typography>
        <QueryState {...query} isEmpty={count === 0} emptyMessage={text.noRecords}>
            <Typography variant='body2'>{fill(text.retained, { count })}</Typography>
            <Typography variant='caption' color='text.secondary'>{text.unverified}</Typography>
        </QueryState>
    </Box>;
};

type Props = { characterId: string; workspaceId: string; isDemo: boolean; identity: Pick<CharacterDetail, 'level' | 'clientBuild'> };

export const JourneyPanel = ({ characterId, workspaceId, isDemo, identity }: Props) => {
    const { journey: text } = useTranslation(charactersText);
    const deathText = useTranslation(deathLogText);
    const format = useMessageFormat();
    const character = Guid.parse(characterId);
    const [result] = JourneyForCharacter.use({ id: character });
    const workspace = Guid.parse(workspaceId);
    const [deathLog] = DeathsForCharacter.use({ workspaceId: workspace, characterId: character });
    const records = deathLog.data[0]?.records ?? [];
    const [filter, setFilter] = useState<Filter>('all');
    const headingId = useId();
    const moments = useMemo(() => result.data?.moments ?? [], [result.data]);
    const durations = useMemo(() => timeToLevel(moments), [moments]);
    const showDeathLog = filter === 'all' || filter === 'deaths';
    const shown = timelineRows(moments, showDeathLog ? records : [], filter, text, deathText.timelineTitle);
    const deaths = moments.filter(moment => moment.kind === JourneyMomentKind.died).length;
    const highest = moments.reduce((level, moment) => moment.kind === JourneyMomentKind.levelReached ? Math.max(level, moment.number ?? 0) : level, 0);

    return (
        <Paper variant='outlined' component='section' aria-labelledby={headingId} sx={{ p: { xs: 1.5, sm: 2 }, display: 'grid', gap: 1.5 }}>
            <Typography id={headingId} variant='h2' component='h2'>{text.title}</Typography>
            <JourneyImport characterId={characterId} workspaceId={workspaceId} isDemo={isDemo} />
            <HardcoreFactsPanel characterId={character} workspaceId={workspace} identity={identity}>
                <DeathLogStatus count={records.length} isPerforming={deathLog.isPerforming} hasData={deathLog.hasData}
                    isAuthorized={deathLog.isAuthorized} isSuccess={deathLog.isSuccess} />
            </HardcoreFactsPanel>
            {moments.length === 0 && records.length === 0 ? (
                <Typography color='text.secondary'>{text.empty}</Typography>
            ) : (
                <>
                    {moments.length > 0 && <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }} aria-label={text.totals}>
                        <Chip label={format.fill(text.highest, { level: highest || text.none })} />
                        <Chip label={format.fill(records.length ? deathText.importedDeaths : text.deaths, { count: deaths })} />
                        <Chip label={format.fill(text.moments, { count: moments.length })} />
                    </Box>}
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
                            {shown.map(row => (
                                <Box component='li' key={row.key} sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                                    <Typography variant='body2' color='text.secondary' sx={{ minWidth: { sm: 150 } }}>{format.instant(row.at)}</Typography>
                                    <Typography variant='body2'>{row.description}</Typography>
                                </Box>
                            ))}
                        </Box>
                    )}
                </>
            )}
        </Paper>
    );
};
