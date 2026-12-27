// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useMemo, useRef, useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { QueryState, type QueryStateProps } from '../../../Design/QueryState';
import { DeathDescription, type DeathRecord } from '../../Deaths/DeathDescription';
import { DeathsForCharacter } from '../../Deaths/Observing/Observing';
import { deathLogText } from '../../Deaths/deathLogText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { charactersText, type CharactersText } from '../../charactersText';
import type { JourneyMoment } from '../JourneyMoment';
import { JourneyMomentKind } from '../JourneyMomentKind';
import { JourneyForCharacter } from './Timeline';
import { JourneyImport } from './JourneyImport';
import { HardcoreFactsPanel } from '../Hardcore/HardcoreFactsPanel';
import type { CharacterDetail } from '../../Roster/Detail/Detail';
import { DateGame } from '../DateGame/DateGame';
import type { GameMoment } from '../DateGame/dateGame';
import { dateGameText } from '../DateGame/dateGameText';
import { formatDuration, timeToLevel } from './journeyStats';
import './JourneyPanel.css';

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

/** The moments Guess the date may ask about: no deaths, and nothing the file left without a level or a name. */
const gameMoments = (moments: JourneyMoment[], text: CharactersText['journey']): GameMoment[] => moments.flatMap(moment => {
    const isLevel = moment.kind === JourneyMomentKind.levelReached;
    if (moment.kind === JourneyMomentKind.died || !(isLevel ? moment.number : moment.subject)) return [];
    return [{ key: moment.key, label: describeMoment(moment, text), at: moment.occurredAt, isLevel }];
});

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

type DeathLogStatusProps = Pick<QueryStateProps, 'isReady' | 'isPerforming' | 'hasData' | 'isAuthorized' | 'isSuccess'> & { count: number };

const DeathLogStatus = ({ count, ...query }: DeathLogStatusProps) => {
    const text = useTranslation(deathLogText);
    const { fill } = useMessageFormat();
    return <div>
        <h4 className='journey-panel__heading'>{text.timelineTitle}</h4>
        <QueryState {...query} hasData={query.hasData} isEmpty={count === 0} emptyMessage={text.noRecords}>
            <p className='journey-panel__line'>{fill(text.retained, { count })}</p>
            <span className='journey-panel__caption'>{text.unverified}</span>
        </QueryState>
    </div>;
};

type Props = { characterId: string; workspaceId: string; isDemo: boolean; identity: Pick<CharacterDetail, 'level' | 'clientBuild'> };

export const JourneyPanel = ({ characterId, workspaceId, isDemo, identity }: Props) => {
    const { journey: text } = useTranslation(charactersText);
    const deathText = useTranslation(deathLogText);
    const gameText = useTranslation(dateGameText);
    const format = useMessageFormat();
    const character = Guid.parse(characterId);
    const [result] = JourneyForCharacter.use({ id: character });
    const workspace = Guid.parse(workspaceId);
    const [deathLog] = DeathsForCharacter.use({ workspaceId: workspace, characterId: character });
    const records = deathLog.data[0]?.records ?? [];
    const [filter, setFilter] = useState<Filter>('all');
    const [playing, setPlaying] = useState(false);
    const playButton = useRef<HTMLButtonElement>(null);
    const hasPlayed = useRef(false);
    useEffect(() => {
        if (playing) hasPlayed.current = true;
        else if (hasPlayed.current) playButton.current?.focus();
    }, [playing]);
    const headingId = useId();
    const moments = useMemo(() => result.data?.moments ?? [], [result.data]);
    const durations = useMemo(() => timeToLevel(moments), [moments]);
    const showDeathLog = filter === 'all' || filter === 'deaths';
    const shown = timelineRows(moments, showDeathLog ? records : [], filter, text, deathText.timelineTitle);
    const deaths = moments.filter(moment => moment.kind === JourneyMomentKind.died).length;
    const highest = moments.reduce((level, moment) => moment.kind === JourneyMomentKind.levelReached ? Math.max(level, moment.number ?? 0) : level, 0);

    return (
        <Surface as='section' className='journey-panel' aria-labelledby={headingId}>
            <h2 id={headingId} className='journey-panel__title'>{text.title}</h2>
            <JourneyImport characterId={characterId} workspaceId={workspaceId} isDemo={isDemo} />
            <HardcoreFactsPanel characterId={character} workspaceId={workspace} identity={identity}>
                <DeathLogStatus count={records.length} isReady={deathLog.isReady} isPerforming={deathLog.isPerforming} hasData={deathLog.hasData}
                    isAuthorized={deathLog.isAuthorized} isSuccess={deathLog.isSuccess} />
            </HardcoreFactsPanel>
            {moments.length === 0 && records.length === 0 ? (
                <p className='journey-panel__line journey-panel__line--secondary'>{text.empty}</p>
            ) : (
                <>
                    {moments.length > 0 && <div className='journey-panel__chips' aria-label={text.totals}>
                        <Tag value={format.fill(text.highest, { level: highest || text.none })} />
                        <Tag value={format.fill(records.length ? deathText.importedDeaths : text.deaths, { count: deaths })} />
                        <Tag value={format.fill(text.moments, { count: moments.length })} />
                    </div>}
                    {durations.length > 0 && (
                        <div>
                            <h6 className='journey-panel__heading'>{text.timeToLevel}</h6>
                            <ul aria-label={text.timeToLevel} className='journey-panel__list journey-panel__durations'>
                                {durations.map(item => <li key={item.level}>{format.fill(text.levelDuration, { level: item.level, duration: formatDuration(item.seconds, text, format) })}</li>)}
                            </ul>
                            <p className='journey-panel__line journey-panel__line--secondary'>{text.timeToLevelNote}</p>
                        </div>
                    )}
                    {playing ? <DateGame moments={gameMoments(moments, text)} onClose={() => setPlaying(false)} /> : <>
                        {moments.length > 0 && (
                            <Button ref={playButton} variant='outline' className='journey-panel__play' onClick={() => setPlaying(true)}>{gameText.play}</Button>
                        )}
                        <div role='group' aria-label={text.filterLabel} className='journey-panel__chips'>
                            {filters.map(item => (
                                <Button
                                    key={item.value}
                                    size='small'
                                    shape='pill'
                                    variant={filter === item.value ? 'solid' : 'outline'}
                                    label={text[item.label]}
                                    aria-pressed={filter === item.value}
                                    onClick={() => setFilter(item.value)}
                                />
                            ))}
                        </div>
                        {shown.length === 0 ? <div role='alert'><Message severity='info' text={text.nothingOfKind} live={false} /></div> : (
                            <ol aria-label={text.timeline} className='journey-panel__timeline'>
                                {shown.map(row => (
                                    <li key={row.key} className='journey-panel__moment'>
                                        <p className='journey-panel__line journey-panel__line--secondary journey-panel__when'>{format.instant(row.at)}</p>
                                        <p className='journey-panel__line'>{row.description}</p>
                                    </li>
                                ))}
                            </ol>
                        )}
                    </>}
                </>
            )}
        </Surface>
    );
};
