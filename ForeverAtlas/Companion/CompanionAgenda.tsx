// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { agendaText } from '../Agenda/agendaText';
import { formatUntil, type AgendaItem } from '../Agenda/agendaItems';
import { useAgendaItems } from '../Agenda/useAgendaItems';
import { QueryState } from '../Design/QueryState';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { companionText } from './companionText';
import './CompanionStrip.css';

const isTimedDueItem = (item: AgendaItem): item is AgendaItem & { at: Date } =>
    !!item.at && Number.isFinite(item.at.getTime()) && item.state !== 'unknown' && item.state !== 'stale' && item.type !== 'goldGoal';

export const CompanionAgenda = ({ workspaceId, now }: { workspaceId: Guid; now: Date }) => {
    const text = useTranslation(companionText);
    const { until, states } = useTranslation(agendaText);
    const characters = useCharacterNames(workspaceId.toString());
    const { items, timers, reminders, mail, tradeWindows } = useAgendaItems(workspaceId, now);
    const sources = [timers, reminders, mail, tradeWindows];
    const next = items.filter(isTimedDueItem).sort((a, b) => a.at.getTime() - b.at.getTime()).slice(0, 3);

    return <section aria-labelledby='strip-due' className='companion-strip__section'>
        <h2 id='strip-due' className='companion-strip__heading'>{text.due}</h2>
        <QueryState isReady={sources.every(query => query.isReady)} isAuthorized={sources.every(query => query.isAuthorized)}
            isSuccess={sources.every(query => query.isSuccess || query.isPerforming)}
            isPerforming={sources.some(query => query.isPerforming)} hasData={next.length > 0}
            isEmpty={next.length === 0} emptyMessage={text.noDue}>
            <ol className='companion-strip__list'>
                {next.map(item => <li key={item.key} className='companion-strip__item'>
                    <p className='companion-strip__item-title'>{item.title}</p>
                    <p className='companion-strip__detail'>
                        {characters.nameOf(item.characterId)} · {formatUntil(item.at, now, until)}
                        {item.state === 'inferred' && ` · ${states.inferred}`}
                        {(item.type === 'mail' || item.type === 'tradeWindow') && ` · ${text.estimated}`}
                    </p>
                </li>)}
            </ol>
        </QueryState>
    </section>;
};
