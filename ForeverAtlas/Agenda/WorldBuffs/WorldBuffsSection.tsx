// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Paper, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { WorldBuffsInWorkspace, WorldBuffTimersInWorkspace } from './Observing/Observing';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatDuration, formatInstant } from '../../Farming/money';
import { formatRelative } from '../../Design/format';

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

const eventLabels: Record<string, string> = {
    'drop': 'buff dropped',
    'npc-killed': 'NPC killed',
    'yell': 'NPC yell seen',
    'picked': 'picked',
    'hand-in': 'quest handed in',
};

const sourceLabels: Record<string, string> = {
    'nova-world-buffs': 'NovaWorldBuffs',
    'forever-atlas-addon': 'Forever Atlas addon',
};

const sourceLabel = (source: string | undefined): string => sourceLabels[source ?? ''] ?? source ?? 'Unknown source';

const stale = (observedAt: Date | string | undefined): string => `observed at ${formatInstant(observedAt)}, may be stale`;

const shownTimers = 30;

/** World buffs and timer events exactly as a source recorded them. Nothing here is counted down or predicted. */
export const WorldBuffsSection = ({ workspaceId, characters, now }: { workspaceId: string; characters: CharacterNames; now: Date }) => {
    const [buffs] = WorldBuffsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [logs] = WorldBuffTimersInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const observed = (buffs.data ?? []).filter(character => character.buffs.length > 0)
        .sort((a, b) => new Date(b.observedAt).getTime() - new Date(a.observedAt).getTime());
    const timers = (logs.data ?? []).flatMap(log => log.events)
        .sort((a, b) => new Date(b.occurredAt).getTime() - new Date(a.occurredAt).getTime());

    return (
        <Paper variant='outlined' component='section' aria-labelledby='world-buffs-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography id='world-buffs-title' variant='h2' component='h2'>World buffs</Typography>
            <Typography color='text.secondary'>
                Past observations from Classic Era-style addon data. Whether WoW Forever has these buffs, or handles them the same way, is unverified.
                Remaining durations are as recorded at the observation and are not counted down
            </Typography>
            {observed.length === 0 && timers.length === 0 && (
                <Typography color='text.secondary'>No world buff observations. Import a NovaWorldBuffs or Forever Atlas addon file to see what it recorded.</Typography>
            )}
            {observed.map(character => (
                <Box key={character.id.toString()}>
                    <Typography>{characters.nameOf(character.id)} · {sourceLabel(character.source?.toString())}</Typography>
                    <Box component='ul' aria-label={`World buffs observed on ${characters.nameOf(character.id)}`} sx={{ m: 0, pl: 2 }}>
                        {character.buffs.map(buff => (
                            <Typography component='li' key={`${buff.spellId ?? ''}:${buff.kind}:${buff.name ?? ''}`}>
                                {buff.name ?? buffLabels[buff.kind] ?? buff.kind}: {formatDuration(buff.remainingSeconds)} remaining when observed
                            </Typography>
                        ))}
                    </Box>
                    <Typography color='text.secondary'>{stale(character.observedAt)}</Typography>
                </Box>
            ))}
            {timers.length > 0 && (
                <Box>
                    <Typography>Recorded timer events</Typography>
                    <Box component='ul' aria-label='Recorded world buff timer events' sx={{ m: 0, pl: 2 }}>
                        {timers.slice(0, shownTimers).map(timer => (
                            <Typography component='li' key={`${timer.source ?? ''}:${timer.recordId}`}>
                                {buffLabels[timer.buff] ?? timer.buff}{timer.spot ? ` ${timer.spot}` : ''}: {eventLabels[timer.event] ?? timer.event} {formatRelative(timer.occurredAt, now)}
                                {' · '}{[timer.realm, timer.faction, timer.layerId ? `layer ${timer.layerId}` : undefined].filter(Boolean).join(' · ')}
                                {' · '}{sourceLabel(timer.source?.toString())}, {stale(timer.occurredAt)}
                            </Typography>
                        ))}
                    </Box>
                    {timers.length > shownTimers && <Typography color='text.secondary'>Showing the {shownTimers} most recent of {timers.length} recorded events.</Typography>}
                    <Typography color='text.secondary'>
                        The time is the one the addon stored. It can come from another player through the addon's sync, and it says nothing about when the buff is next available
                    </Typography>
                </Box>
            )}
        </Paper>
    );
};
