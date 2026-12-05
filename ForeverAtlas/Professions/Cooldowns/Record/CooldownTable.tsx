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
    const { cooldowns: text } = useTranslation(professionsText);
    switch (status) {
        case 'ready': return <Chip size='small' color='success' label={text.ready} />;
        case 'waiting': return <Chip size='small' color='warning' label={text.waiting} />;
        default: return <Chip size='small' variant='outlined' label={text.unknown} />;
    }
};

const rowKey = (cooldown: MatrixCooldown) => `${cooldown.characterId}:${cooldown.cooldownGroup}`;

/** Cooldown groups of known recipes. Readiness uses the latest addon observation or manual record. */
export const CooldownTable = ({ cooldowns }: { cooldowns: MatrixCooldown[] }) => {
    const { aria, cooldowns: text } = useTranslation(professionsText);
    const format = useMessageFormat();
    const [command] = RecordProfessionCooldown.use();
    const [editing, setEditing] = useState<string>();
    const [readyAt, setReadyAt] = useState('');
    const { busy, errors, run } = useCommandRunner(text.failed);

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
        return <Typography color='text.secondary'>{text.empty}</Typography>;
    }

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.label} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            {[text.headings.character, text.headings.group, text.headings.sharedBy, text.headings.length, text.headings.readiness, text.headings.readyAt, text.headings.recorded, ''].map((heading, index) => <TableCell key={index}>{heading}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {cooldowns.map(cooldown => (
                            <TableRow key={rowKey(cooldown)}>
                                <TableCell>{cooldown.characterName}</TableCell>
                                <TableCell>{cooldown.cooldownGroup.startsWith('recipe:') ? text.perRecipe : cooldown.cooldownGroup}</TableCell>
                                <TableCell>{cooldown.recipes.join(', ')}</TableCell>
                                <TableCell>{cooldown.cooldownHours !== undefined && cooldown.cooldownHours !== null ? format.fill(text.fixtureHours, { hours: cooldown.cooldownHours }) : text.unknown}</TableCell>
                                <TableCell><StatusChip status={cooldown.status} /></TableCell>
                                <TableCell>{cooldown.readyAt ? format.dateTime(cooldown.readyAt) : text.neverRecorded}</TableCell>
                                <TableCell>{cooldown.recordedAt ? format.fill(text.recordedBy, { when: formatRelative(cooldown.recordedAt, undefined, format.locale), source: cooldown.source === 'addon' ? text.addon : text.manual }) : '—'}</TableCell>
                                <TableCell>
                                    {editing === rowKey(cooldown) ? (
                                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                                            <TextField size='small' type='datetime-local' label={text.readyAtField} value={readyAt} onChange={event => setReadyAt(event.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                                            <Button size='small' variant='contained' aria-label={format.fill(aria.saveCooldown, labels(cooldown))} onClick={() => save(cooldown)} disabled={busy || !isValid}>{text.save}</Button>
                                            <Button size='small' aria-label={format.fill(aria.cancelCooldown, labels(cooldown))} onClick={() => setEditing(undefined)} disabled={busy}>{text.cancel}</Button>
                                        </Box>
                                    ) : (
                                        <Button size='small' aria-label={format.fill(aria.recordCooldown, labels(cooldown))} onClick={() => { setEditing(rowKey(cooldown)); setReadyAt(''); }}>{text.record}</Button>
                                    )}
                                </TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
            <Typography variant='caption' color='text.secondary'>{text.hint}</Typography>
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
