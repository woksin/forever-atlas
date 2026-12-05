// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { HourlyCapInWorkspace, LogInstanceEntry, SetInstanceEntryCap } from './index';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { formatInstant, fromLocalInput, toLocalInput } from '../../Farming/money';

/** Manual log of instance entries against an hourly cap the player chooses. */
export const InstanceTracker = ({ workspaceId, characters, now }: { workspaceId: string; characters: CharacterNames; now: Date }) => {
    const [result] = HourlyCapInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [log] = LogInstanceEntry.use();
    const [setCap] = SetInstanceEntryCap.use();
    const runner = useCommandRunner();
    const [characterId, setCharacterId] = useState('');
    const [instance, setInstance] = useState('');
    const [enteredText, setEnteredText] = useState('');
    const [capText, setCapText] = useState('');
    const cap = result.data?.[0];
    const enteredAt = fromLocalInput(enteredText) ?? now;
    const capValue = Number(capText);
    const capValid = Number.isInteger(capValue) && capValue >= 1 && capValue <= 100;

    const logEntry = async () => {
        if (!characterId || !instance.trim()) return;
        const done = await runner.run(() => {
            log.workspaceId = Guid.parse(workspaceId) as never;
            log.characterId = Guid.parse(characterId) as never;
            log.instance = instance.trim();
            log.enteredAt = enteredAt;
            return log.execute();
        }, 'The entry could not be logged.');
        if (done) setInstance('');
    };

    const saveCap = async () => {
        if (!capValid) return;
        const done = await runner.run(() => {
            setCap.workspaceId = Guid.parse(workspaceId) as never;
            setCap.entriesPerHour = capValue;
            return setCap.execute();
        }, 'The cap could not be saved.');
        if (done) setCapText('');
    };

    return (
        <Paper variant='outlined' component='section' aria-labelledby='instance-tracker-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography id='instance-tracker-title' variant='h2' component='h2'>Instance entries</Typography>
            <Typography color='text.secondary'>
                Only the entries you log here are counted; the game does not report them to the addon.
            </Typography>
            {cap && (
                <Box>
                    <Typography>
                        {cap.entriesInLastHour} of {cap.capPerHour} entries in the last hour
                        {cap.isDefaultCap && ' (cap: classic-era default, unverified for Forever)'}
                    </Typography>
                    <Typography color='text.secondary'>
                        {cap.nextSlotAt ? `Next slot opens ${formatInstant(cap.nextSlotAt)}` : `${cap.remaining} slots free now`}
                    </Typography>
                </Box>
            )}
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start' }}>
                <TextField select size='small' label='Character' value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 170 }}>
                    {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                </TextField>
                <TextField size='small' label='Instance' value={instance} onChange={e => setInstance(e.target.value)} sx={{ minWidth: 200 }} slotProps={{ htmlInput: { maxLength: 96 } }} />
                <TextField size='small' type='datetime-local' label='Entered at (local time)' value={enteredText} onChange={e => setEnteredText(e.target.value)} helperText={`Leave empty for now (${toLocalInput(now).replace('T', ' ')}).`} slotProps={{ inputLabel: { shrink: true } }} />
                <Button variant='contained' disabled={runner.busy || !characterId || !instance.trim()} onClick={logEntry}>Log instance entry</Button>
            </Box>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start' }}>
                <TextField size='small' type='number' label='Entries per hour cap' value={capText} onChange={e => setCapText(e.target.value)} helperText='1 to 100. The real limit on Forever is not verified; set the one you trust.' slotProps={{ htmlInput: { min: 1, max: 100 } }} sx={{ minWidth: 220 }} />
                <Button variant='outlined' disabled={runner.busy || !capValid} onClick={saveCap}>Save cap</Button>
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Paper>
    );
};
