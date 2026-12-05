// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Paper, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { WorldBuffsInWorkspace, WorldBuffTimersInWorkspace } from './Observing/Observing';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatDuration, formatInstant } from '../../Farming/money';
import { formatRelative } from '../../Design/format';
import { agendaText } from '../agendaText';
import { fillTemplate } from '../../Localization/fillTemplate';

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
        <Paper variant='outlined' component='section' aria-labelledby='world-buffs-title' sx={{ p: { xs: 1.5, sm: 2 }, display: 'flex', flexDirection: 'column', gap: 2, overflowWrap: 'anywhere' }}>
            <Typography id='world-buffs-title' variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.note}</Typography>
            {observed.length === 0 && timers.length === 0 && (
                <Typography color='text.secondary'>{text.none}</Typography>
            )}
            {observed.map(character => (
                <Box key={character.id.toString()}>
                    <Typography>{characters.nameOf(character.id)} · {sourceLabel(character.source?.toString())}</Typography>
                    <Box component='ul' aria-label={fillTemplate(text.observedOn, { name: characters.nameOf(character.id) })} sx={{ m: 0, pl: 2 }}>
                        {character.buffs.map(buff => (
                            <Typography component='li' key={`${buff.spellId ?? ''}:${buff.kind}:${buff.name ?? ''}`}>
                                {fillTemplate(text.remaining, { name: buff.name ?? buffLabels[buff.kind] ?? buff.kind, duration: formatDuration(buff.remainingSeconds, until.unknown) })}
                            </Typography>
                        ))}
                    </Box>
                    <Typography color='text.secondary'>{stale(character.observedAt)}</Typography>
                </Box>
            ))}
            {timers.length > 0 && (
                <Box>
                    <Typography>{text.timerEvents}</Typography>
                    <Box component='ul' aria-label={text.timerEventsLabel} sx={{ m: 0, pl: 2 }}>
                        {timers.slice(0, shownTimers).map(timer => (
                            <Typography component='li' key={`${timer.source ?? ''}:${timer.recordId}`}>
                                {buffLabels[timer.buff] ?? timer.buff}{timer.spot ? ` ${timer.spot}` : ''}: {eventLabels[timer.event] ?? timer.event} {formatRelative(timer.occurredAt, now, locale)}
                                {' · '}{[timer.realm, timer.faction, timer.layerId ? fillTemplate(text.layer, { id: timer.layerId }) : undefined].filter(Boolean).join(' · ')}
                                {' · '}{sourceLabel(timer.source?.toString())}, {stale(timer.occurredAt)}
                            </Typography>
                        ))}
                    </Box>
                    {timers.length > shownTimers && <Typography color='text.secondary'>{fillTemplate(text.showing, { shown: shownTimers, total: timers.length })}</Typography>}
                    <Typography color='text.secondary'>{text.timeNote}</Typography>
                </Box>
            )}
        </Paper>
    );
};
