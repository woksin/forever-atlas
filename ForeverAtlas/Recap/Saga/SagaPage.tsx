// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { JourneyMomentKind } from '../../Characters/Journey/JourneyMomentKind';
import { CharactersInWorkspace, type CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { formatSignedCopper } from '../../Farming/money';
import { fillTemplate } from '../../Localization/fillTemplate';
import { SagaForCharacter, type SagaChapter, type SagaMoment } from './Saga';
import { SagaActivity } from './SagaActivity';
import { sagaTemplates, type SagaText } from './sagaTemplates';
import { monthLabel, WrappedSlides } from './WrappedSlides';

type Props = { workspaceId: Guid; timeZoneId: string; today: string };

const momentText = (moment: SagaMoment, text: SagaText, number: Intl.NumberFormat) => {
    if (moment.kind === JourneyMomentKind.zoneFirstVisited && moment.subject) return fillTemplate(text.visited, { zone: moment.subject });
    if (moment.kind === JourneyMomentKind.bossKilled) return moment.subject ? fillTemplate(text.boss, { boss: moment.subject }) : text.unknownBoss;
    if (moment.kind === JourneyMomentKind.levelReached && moment.level != null) return fillTemplate(text.reached, { level: number.format(moment.level) });
};

const Chapter = ({ chapter, character, timeZoneId }: { chapter: SagaChapter; character: string; timeZoneId: string }) => {
    const text = useTranslation(sagaTemplates);
    const locale = useLocale()?.formatLocale ?? 'en';
    const activity = SagaActivity[chapter.activity] as keyof SagaText['chapterTitles'];
    const title = chapter.zone ? fillTemplate(text.zoneTitle, { zone: chapter.zone }) : text.chapterTitles[activity];
    const story = chapter.zone ? fillTemplate(text.zoneStory, { zone: chapter.zone, character }) : fillTemplate(text.chapterStories[activity], { character });
    const number = new Intl.NumberFormat(locale);
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: timeZoneId });
    return <Panel title={title}>
        <p><time dateTime={chapter.month}>{monthLabel(chapter.month, locale)}</time></p>
        <p>{story}</p>
        <ChapterStats chapter={chapter} text={text} locale={locale} />
        {chapter.moments.length > 0 && <details>
            <summary>{text.moments}</summary>
            <ul>{chapter.moments.map((moment, index) => <li key={index}>
                <time dateTime={moment.at.toISOString()}>{date.format(moment.at)}</time>{' — '}{momentText(moment, text, number)}
            </li>)}</ul>
        </details>}
    </Panel>;
};

const ChapterStats = ({ chapter, text, locale }: { chapter: SagaChapter; text: SagaText; locale: string }) => {
    const number = new Intl.NumberFormat(locale);
    const gold = (copper: number) => formatSignedCopper(copper, false, locale);
    const farm = chapter.bestFarm;
    const rate = farm && gold(farm.copperPerHour);
    const bestFarm = farm?.routeName && rate ? fillTemplate(text.farmRoute, { route: farm.routeName, rate }) : rate && fillTemplate(text.farmRate, { rate });
    const ledger = chapter.ledger;
    const figures = [
        [text.levels, chapter.levels.map(level => number.format(level)).join(', ')],
        [text.deaths, chapter.deaths], [text.farmSessions, chapter.farmSessions], [text.bestFarm, bestFarm],
        [text.ledger, ledger && fillTemplate(text.cashRange, { minimum: gold(ledger.minimumCopper), maximum: gold(ledger.maximumCopper) })],
        [text.goals, chapter.goalsDone], [text.feats, chapter.featsEarned],
    ] as const;
    const present = figures.filter(([, value]) => value);
    return present.length > 0 && <dl>{present.map(([label, value]) => <div key={label}>
        <dt>{label}</dt><dd>{typeof value === 'number' ? number.format(value) : value}</dd>
    </div>)}</dl>;
};

const CharacterSaga = ({ workspaceId, timeZoneId, today, character }: Props & { character: CharacterDirectoryEntry }) => {
    const text = useTranslation(sagaTemplates);
    const [result] = SagaForCharacter.use({ workspaceId, characterId: character.id, timeZoneId });
    const chapters = result.data?.chapters;
    return <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
        isSuccess={result.isSuccess} isEmpty={!chapters?.length} emptyMessage={text.empty}>
        {chapters && <>
            <WrappedSlides workspaceId={workspaceId} characterId={character.id} chapters={chapters} today={today} />
            {chapters.map(chapter => <Chapter key={chapter.month} chapter={chapter} character={character.name} timeZoneId={timeZoneId} />)}
        </>}
    </QueryState>;
};

const SagaRoster = (props: Props) => {
    const { workspaceId, timeZoneId } = props;
    const text = useTranslation(sagaTemplates);
    const id = useId();
    const [selected, setSelected] = useState('');
    const [result] = CharactersInWorkspace.use({ workspaceId });
    const roster = (result.data ?? []).filter(row => !row.isDemo && !row.isLinkedAlias && row.workspaceId.toString() === workspaceId.toString());
    const character = roster.find(row => row.id.toString() === selected) ?? roster[0];
    return <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
        isSuccess={result.isSuccess} isEmpty={!character} emptyMessage={text.noCharacters}>
        <div className='recap-filters'>
            <div className='recap-field'>
                <label htmlFor={id}>{text.character}</label>
                <select id={id} value={character?.id.toString() ?? ''} onChange={event => setSelected(event.target.value)}>
                    {roster.map(row => <option key={row.id.toString()} value={row.id.toString()}>{row.name}</option>)}
                </select>
            </div>
        </div>
        {character && <CharacterSaga key={`${character.id}/${timeZoneId}`} {...props} character={character} />}
    </QueryState>;
};

export const SagaPage = ({ isDemo, ...props }: Props & { isDemo: boolean }) => {
    const text = useTranslation(sagaTemplates);
    return <>
        <p className='recap-text'>{isDemo ? text.demo : text.intro}</p>
        {!isDemo && <SagaRoster {...props} />}
    </>;
};
