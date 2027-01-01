// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { FoldedSection } from '../../Design/FoldedSection';
import { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { WorldBuffsInWorkspace, WorldBuffTimersInWorkspace } from './Observing/Observing';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatDuration, formatInstant } from '../../Farming/money';
import { formatRelative } from '../../Design/format';
import { agendaText } from '../agendaText';
import { fillTemplate } from '../../Localization/fillTemplate';
import '../agenda.css';

const buffLabels: Record<string, string> = {
    'rend': 'Warchief\'s Blessing (Rend)',
    'dragonslayer': 'Rallying Cry of the Dragonslayer (Onyxia or Nefarian head)',
    'onyxia': 'Onyxia head',
    'nefarian': 'Nefarian head',
    'zandalar': 'Spirit of Zandalar',
    'songflower': 'Songflower Serenade',
    'darkmoon': 'Darkmoon Faire fortune',
    'dire-maul': 'Dire Maul tribute buff',
};

const shownTimers = 30;

/** World buffs and timer events exactly as a source recorded them. Nothing here is counted down or predicted. */
export const WorldBuffsSection = ({ workspaceId, characters, now }: { workspaceId: string; characters: CharacterNames; now: Date }) => {
    const { worldBuffs: text, until } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [choice, setChoice] = useState<boolean>();
    const eventLabels = text.events as Record<string, string>;
    const sourceLabels = text.sources as Record<string, string>;
    const sourceLabel = (source: string | undefined): string => sourceLabels[source ?? ''] ?? source ?? text.unknownSource;
    const stale = (observedAt: Date | string | undefined): string => fillTemplate(text.stale, { when: formatInstant(observedAt, until.unknown, locale) });
    const [buffs] = WorldBuffsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [logs] = WorldBuffTimersInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const observed = (buffs.data ?? []).filter(character => character.buffs.length > 0)
        .sort((a, b) => new Date(b.observedAt).getTime() - new Date(a.observedAt).getTime());
    const timers = (logs.data ?? []).flatMap(log => log.events)
        .sort((a, b) => new Date(b.occurredAt).getTime() - new Date(a.occurredAt).getTime());

    return (
        <FoldedSection title={text.title} titleId='world-buffs-title' level='h2' choice={choice} onChoose={setChoice}>
            <p className='agenda-text agenda-secondary'>{text.note}</p>
            {observed.length === 0 && timers.length === 0 && (
                <p className='agenda-text agenda-secondary'>{text.none}</p>
            )}
            {observed.map(character => (
                <div key={character.id.toString()}>
                    <p className='agenda-text'>{characters.nameOf(character.id)} · {sourceLabel(character.source?.toString())}</p>
                    <ul aria-label={fillTemplate(text.observedOn, { name: characters.nameOf(character.id) })} className='agenda-list agenda-list--flush'>
                        {character.buffs.map(buff => (
                            <li key={`${buff.spellId ?? ''}:${buff.kind}:${buff.name ?? ''}`} className='agenda-text'>
                                {fillTemplate(text.remaining, { name: buff.name ?? buffLabels[buff.kind] ?? buff.kind, duration: formatDuration(buff.remainingSeconds, until.unknown) })}
                            </li>
                        ))}
                    </ul>
                    <p className='agenda-text agenda-secondary'>{stale(character.observedAt)}</p>
                </div>
            ))}
            {timers.length > 0 && (
                <div>
                    <p className='agenda-text'>{text.timerEvents}</p>
                    <ul aria-label={text.timerEventsLabel} className='agenda-list agenda-list--flush'>
                        {timers.slice(0, shownTimers).map(timer => (
                            <li key={`${timer.source ?? ''}:${timer.recordId}`} className='agenda-text'>
                                {buffLabels[timer.buff] ?? timer.buff}{timer.spot ? ` ${timer.spot}` : ''}: {eventLabels[timer.event] ?? timer.event} {formatRelative(timer.occurredAt, now, locale)}
                                {' · '}{[timer.realm, timer.faction, timer.layerId ? fillTemplate(text.layer, { id: timer.layerId }) : undefined].filter(Boolean).join(' · ')}
                                {' · '}{sourceLabel(timer.source?.toString())}, {stale(timer.occurredAt)}
                            </li>
                        ))}
                    </ul>
                    {timers.length > shownTimers && <p className='agenda-text agenda-secondary'>{fillTemplate(text.showing, { shown: shownTimers, total: timers.length })}</p>}
                    <p className='agenda-text agenda-secondary'>{text.timeNote}</p>
                </div>
            )}
        </FoldedSection>
    );
};
