// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Chip, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { AltQuestOverlapInWorkspace } from './Overlap';
import { overlapText } from './overlapText';

const stateKeys = ['inProgress', 'completedInLog', 'notInLog', 'notObserved'] as const;

/** Quests that two or more of the player's own characters carry, grouped by zone, with each character's state and last-read age. */
export const AltQuestOverlapPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(overlapText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [result] = AltQuestOverlapInWorkspace.use({ workspaceId });
    const rows = [...result.data];
    const zones = new Map<string, typeof rows>();
    for (const row of rows) {
        const zone = row.zone ?? '';
        zones.set(zone, [...(zones.get(zone) ?? []), row]);
    }
    const now = new Date();

    return (
        <Paper variant='outlined' component='section' aria-labelledby='alt-quest-overlap' sx={{ p: { xs: 1.5, sm: 2 }, display: 'grid', gap: 1.5, minWidth: 0 }}>
            <Typography id='alt-quest-overlap' variant='h2' component='h2'>{text.title}</Typography>
            <Alert severity='info'>{text.caution}</Alert>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={rows.length === 0} emptyMessage={text.empty}>
                {[...zones.entries()].map(([zone, quests]) => {
                    const heading = `alt-quest-zone-${zone || 'unknown'}`;
                    return (
                        <Box key={zone} component='section' aria-labelledby={heading} sx={{ display: 'grid', gap: 1, minWidth: 0 }}>
                            <Typography id={heading} variant='h3' component='h3'>
                                {fillTemplate(text.zoneCount, { zone: zone || text.unknownZone, count: quests.length })}
                            </Typography>
                            {quests.map(quest => {
                                const name = quest.name ?? fillTemplate(text.unknownName, { id: quest.questId });
                                return (
                                    <Box key={quest.id} sx={{ display: 'grid', gap: 0.5, minWidth: 0 }}>
                                        <Typography variant='subtitle1' component='h4'>{name}</Typography>
                                        <TableContainer tabIndex={0} aria-label={fillTemplate(text.characters, { name })}>
                                            <CardTable size='small'>
                                                <TableHead>
                                                    <TableRow>
                                                        <TableCell scope='col'>{text.character}</TableCell>
                                                        <TableCell scope='col'>{text.level}</TableCell>
                                                        <TableCell scope='col'>{text.state}</TableCell>
                                                        <TableCell scope='col'>{text.read}</TableCell>
                                                    </TableRow>
                                                </TableHead>
                                                <TableBody>
                                                    {[...quest.characters].map(character => {
                                                        const state = stateKeys[Number(character.state)];
                                                        return (
                                                            <TableRow key={character.character.toString()}>
                                                                <TableCell component='th' scope='row'>{String(character.name)}</TableCell>
                                                                <TableCell>{character.level ?? text.unknown}</TableCell>
                                                                <TableCell>
                                                                    <Chip size='small' variant={state === 'notObserved' ? 'outlined' : 'filled'} color={state === 'inProgress' ? 'primary' : 'default'}
                                                                        label={text.states[state] ?? text.unknown} />
                                                                </TableCell>
                                                                <TableCell>{character.readAt ? formatRelative(character.readAt, now, locale) : text.unknown}</TableCell>
                                                            </TableRow>
                                                        );
                                                    })}
                                                </TableBody>
                                            </CardTable>
                                        </TableContainer>
                                    </Box>
                                );
                            })}
                        </Box>
                    );
                })}
            </QueryState>
        </Paper>
    );
};
