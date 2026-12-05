// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { professionsText } from '../../professionsText';
import { RecordProfessionCooldown } from './Record';
import { MatrixCooldown } from '../../Matrix/Overview/Overview';
import { formatRelative } from '../../../Design/format';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { scrollTableSx } from '../../../Design/responsive';

const StatusChip = ({ status }: { status: string }) => {
    switch (status) {
        case 'ready': return <Chip size='small' color='success' label='Ready' />;
        case 'waiting': return <Chip size='small' color='warning' label='Waiting' />;
        default: return <Chip size='small' variant='outlined' label='Unknown' />;
    }
};

const rowKey = (cooldown: MatrixCooldown) => `${cooldown.characterId}:${cooldown.cooldownGroup}`;

/** Cooldown groups of known recipes. Readiness uses the latest addon observation or manual record. */
export const CooldownTable = ({ cooldowns }: { cooldowns: MatrixCooldown[] }) => {
    const { aria } = useTranslation(professionsText);
    const format = useMessageFormat();
    const [command] = RecordProfessionCooldown.use();
    const [editing, setEditing] = useState<string>();
    const [readyAt, setReadyAt] = useState('');
    const { busy, errors, run } = useCommandRunner('The cooldown could not be recorded.');

    const labels = (cooldown: MatrixCooldown) => ({ group: cooldown.cooldownGroup.startsWith('recipe:') ? cooldown.recipes.join(', ') : cooldown.cooldownGroup, character: cooldown.characterName });
    const parsed = readyAt ? new Date(readyAt) : undefined;
    const isValid = !!parsed && !Number.isNaN(parsed.getTime());

    const save = async (cooldown: MatrixCooldown) => {
        const recorded = await run(() => {
            command.characterId = cooldown.characterId;
            command.cooldownGroup = cooldown.cooldownGroup;
            command.readyAt = parsed!;
            return command.execute();
        });
        if (recorded) setEditing(undefined);
    };

    if (cooldowns.length === 0) {
        return <Typography color='text.secondary'>No character is known to have a recipe with a cooldown.</Typography>;
    }

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Profession cooldowns' sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            {['Character', 'Cooldown group', 'Shared by', 'Length', 'Readiness', 'Ready at', 'Recorded', ''].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {cooldowns.map(cooldown => (
                            <TableRow key={rowKey(cooldown)}>
                                <TableCell>{cooldown.characterName}</TableCell>
                                <TableCell>{cooldown.cooldownGroup.startsWith('recipe:') ? 'Per recipe' : cooldown.cooldownGroup}</TableCell>
                                <TableCell>{cooldown.recipes.join(', ')}</TableCell>
                                <TableCell>{cooldown.cooldownHours !== undefined && cooldown.cooldownHours !== null ? `${cooldown.cooldownHours} h (fixture)` : 'Unknown'}</TableCell>
                                <TableCell><StatusChip status={cooldown.status} /></TableCell>
                                <TableCell>{cooldown.readyAt ? new Date(cooldown.readyAt).toLocaleString() : 'Never recorded'}</TableCell>
                                <TableCell>{cooldown.recordedAt ? `${formatRelative(cooldown.recordedAt)} · ${cooldown.source === 'addon' ? 'Addon' : 'Manual'}` : '—'}</TableCell>
                                <TableCell>
                                    {editing === rowKey(cooldown) ? (
                                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                                            <TextField size='small' type='datetime-local' label='Ready at' value={readyAt} onChange={event => setReadyAt(event.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                                            <Button size='small' variant='contained' aria-label={format.fill(aria.saveCooldown, labels(cooldown))} onClick={() => save(cooldown)} disabled={busy || !isValid}>Save</Button>
                                            <Button size='small' aria-label={format.fill(aria.cancelCooldown, labels(cooldown))} onClick={() => setEditing(undefined)} disabled={busy}>Cancel</Button>
                                        </Box>
                                    ) : (
                                        <Button size='small' aria-label={format.fill(aria.recordCooldown, labels(cooldown))} onClick={() => { setEditing(rowKey(cooldown)); setReadyAt(''); }}>Record</Button>
                                    )}
                                </TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
            <Typography variant='caption' color='text.secondary'>Recipes in one group share one cooldown per character. Enter the time the game shows as ready; a time in the past records it as ready.</Typography>
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
