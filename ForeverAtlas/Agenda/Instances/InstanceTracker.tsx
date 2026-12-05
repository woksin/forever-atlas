// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Link, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AccountCapsInWorkspace } from './Observing/Observing';
import { HourlyCapInWorkspace, LogInstanceEntry, SetInstanceEntryCap } from './index';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { formatInstant, fromLocalInput, toLocalInput } from '../../Farming/money';

/** Observed entries by account, with a separate manual log and a user-configured limit. */
export const InstanceTracker = ({ workspaceId, characters, now }: { workspaceId: string; characters: CharacterNames; now: Date }) => {
    const [result] = HourlyCapInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [accountCaps] = AccountCapsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [log] = LogInstanceEntry.use();
    const [setCap] = SetInstanceEntryCap.use();
    const runner = useCommandRunner();
    const [characterId, setCharacterId] = useState('');
    const [instance, setInstance] = useState('');
    const [enteredText, setEnteredText] = useState('');
    const [capText, setCapText] = useState('');
    const cap = result.data?.[0];
    const imported = accountCaps.data ?? [];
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
                Estimates from partial or older dungeon and raid logs, not the game's lockout count. A lower count does not guarantee entry. If you use two sources for the same account, read one estimate; do not add them together.
            </Typography>
            {imported.length === 0 && <Typography color='text.secondary'>No imported instance entries. Import an addon export to see an account estimate.</Typography>}
            {imported.map(account => (
                <Box key={`${account.source}:${account.accountAlias}`}>
                    <Typography>
                        {account.source === 'nova-instance-tracker' ? 'Nova Instance Tracker' : account.source === 'alts-forever' ? 'Alts Forever' : 'Forever Atlas'} · account …{account.accountAlias.slice(-8)}
                    </Typography>
                    <Typography>Instances this hour: {account.entriesInLastHour} of {account.capPerHour} (unverified cap)</Typography>
                    <Typography color='text.secondary'>
                        {account.nextSlotAt ? `Next slot estimated to free at ${formatInstant(account.nextSlotAt)}` : 'Below the configured cap in this log'}
                        {account.observedAt && ` · Observed ${formatInstant(account.observedAt)}`}
                    </Typography>
                </Box>
            ))}
            {cap && (
                <Box>
                    <Typography>
                        Manual workspace log: {cap.entriesInLastHour} of {cap.capPerHour} in the last hour (not included above)
                    </Typography>
                    <Typography color='text.secondary'>
                        {cap.nextSlotAt ? `Next slot estimated to free at ${formatInstant(cap.nextSlotAt)}` : 'Below the configured cap in this log'}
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
                <TextField size='small' type='number' label='Hourly cap per account (unverified)' value={capText} placeholder={cap?.capPerHour.toString()} onChange={e => setCapText(e.target.value)} helperText='Choose 1–100. Applies to each account separately.' slotProps={{ htmlInput: { min: 1, max: 100 } }} sx={{ minWidth: 220 }} />
                <Button variant='outlined' disabled={runner.busy || !capValid} onClick={saveCap}>Save cap</Button>
            </Box>
            <Typography color='text.secondary'>
                The default of 10 per hour per account comes from the <Link href='https://github.com/KadmaiDev/AltsForever/blob/21735c9fa6f7463d38864c19f980a8fa17f1706e/README.md'>Alts Forever README</Link> and has not been verified in game.
            </Typography>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Paper>
    );
};
