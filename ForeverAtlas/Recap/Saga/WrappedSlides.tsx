// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { JourneyMomentKind } from '../../Characters/Journey/JourneyMomentKind';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { Panel } from '../../Design/Planning';
import { wrappedSlides } from '../../Exporting/Cards/cardFields';
import type { ShareCardSource, WrappedSlide } from '../../Exporting/Cards/cardFields';
import { cardText } from '../../Exporting/Cards/cardText';
import { ShareCardButton } from '../../Exporting/Cards/ShareCardDialog';
import { fillTemplate } from '../../Localization/fillTemplate';
import type { SagaChapter } from './Saga';
import { sagaTemplates } from './sagaTemplates';
import './Saga.css';

type WrappedCounts = Extract<ShareCardSource, { kind: 'wrapped' }>['counts'];

export const monthLabel = (month: string, locale: string) => new Intl.DateTimeFormat(locale, {
    month: 'long', year: 'numeric', timeZone: 'UTC',
}).format(new Date(`${month}-01T00:00:00Z`));

const recorded = (count: number) => count > 0 ? count : undefined;

const summarize = (chapters: SagaChapter[]): Record<WrappedSlide, WrappedCounts> => {
    const levels = [...new Set(chapters.flatMap(chapter => chapter.levels))];
    const moments = chapters.flatMap(chapter => chapter.moments);
    const sum = (count: (chapter: SagaChapter) => number) => recorded(chapters.reduce((total, chapter) => total + count(chapter), 0));
    return {
        levels: { levels: recorded(levels.length), highestLevel: levels.length ? Math.max(...levels) : undefined },
        exploration: { zones: recorded(moments.filter(moment => moment.kind === JourneyMomentKind.zoneFirstVisited).length) },
        encounters: { bosses: recorded(moments.filter(moment => moment.kind === JourneyMomentKind.bossKilled).length), deaths: sum(chapter => chapter.deaths ?? 0) },
        farming: { farms: sum(chapter => chapter.farmSessions) },
        ledger: { ledgerEntries: sum(chapter => chapter.ledger?.entries ?? 0) },
        milestones: { goals: sum(chapter => chapter.goalsDone), feats: sum(chapter => chapter.featsEarned) },
    };
};

type Props = { workspaceId: Guid; characterId: Guid; chapters: SagaChapter[]; today: string };

export const WrappedSlides = ({ workspaceId, characterId, chapters, today }: Props) => {
    const text = useTranslation(sagaTemplates);
    const cards = useTranslation(cardText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [range, setRange] = useState('month');
    const [selected, setSelected] = useState('');
    const years = [...new Set(chapters.map(chapter => chapter.month.slice(0, 4)))].filter(year => year < today.slice(0, 4));
    const months = chapters.map(chapter => chapter.month).filter(month => month < today.slice(0, 7));
    const periods = range === 'year' ? years : months;
    const period = periods.includes(selected) ? selected : periods[0];
    const counts = period ? summarize(chapters.filter(chapter => chapter.month.startsWith(period))) : undefined;
    const number = new Intl.NumberFormat(locale);
    const slides = wrappedSlides.map(slide => ({
        slide, rows: Object.entries(counts?.[slide] ?? {}).filter((entry): entry is [keyof WrappedCounts, number] => entry[1] !== undefined),
    }));
    const empty = slides.filter(({ rows }) => rows.length === 0).map(({ slide }) => cards.wrappedSlides[slide]);
    return <Panel title={text.wrapped}>
        <p>{text.wrappedIntro}</p>
        <div className='recap-filters'>
            <LabeledDropdown label={text.range} value={range} onChange={setRange}
                options={[{ value: 'month', label: text.month }, { value: 'year', label: text.year }]} />
            {period && <LabeledDropdown label={text.period} value={period} onChange={setSelected}
                options={periods.map(value => ({ value, label: range === 'year' ? value : monthLabel(value, locale) }))} />}
        </div>
        {counts ? <>
            <ol className='saga-slides'>
                {slides.filter(({ rows }) => rows.length > 0).map(({ slide, rows }) => <li key={slide} className='saga-slide'>
                    <h3>{cards.wrappedSlides[slide]}</h3>
                    <dl className='saga-figures'>{rows.map(([key, value]) => <div key={key}>
                        <dt>{cards.wrappedCounts[key]}</dt><dd>{number.format(value)}</dd>
                    </div>)}</dl>
                    <ShareCardButton workspaceId={workspaceId} source={{ kind: 'wrapped', slide, characterId, counts: counts[slide] }} />
                </li>)}
            </ol>
            {empty.length > 0 && <p className='recap-text recap-muted'>
                {fillTemplate(text.noSlideRecords, { slides: new Intl.ListFormat(locale, { type: 'conjunction' }).format(empty) })}
            </p>}
        </> : <p role='status'>{text.noWrapped}</p>}
    </Panel>;
};
