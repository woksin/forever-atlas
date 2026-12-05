// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { AccountCapsInWorkspace } from './Observing/Observing';
import { SetInstanceEntryCap } from './Capping/Capping';
import { SetInstanceEntryDailyCap } from './DailyCapping/DailyCapping';
import { InstanceCapSummary } from './InstanceCapSummary';
import { LogInstanceEntry } from './Logging/Logging';
import { HourlyCapInWorkspace } from './Tracking/Tracking';
import { useInstanceCapText } from './useInstanceCapText';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { formatInstant, fromLocalInput, toLocalInput } from '../../Farming/money';
import { agendaText } from '../agendaText';
import { fillTemplate } from '../../Localization/fillTemplate';

/** Observed entries by account, with a separate manual log and optional player limits. */
export const InstanceTracker = ({ workspaceId, characters, now }: { workspaceId: string; characters: CharacterNames; now: Date }) => {
    const [result] = HourlyCapInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [accountCaps] = AccountCapsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [log] = LogInstanceEntry.use();
    const [setCap] = SetInstanceEntryCap.use();
    const [setDailyCap] = SetInstanceEntryDailyCap.use();
    const comparison = useInstanceCapText();
    const runner = useCommandRunner();
    const { instances: text, until } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const when = (value: Date | string | undefined) => formatInstant(value, until.unknown, locale);
    const [characterId, setCharacterId] = useState('');
    const [instance, setInstance] = useState('');
    const [enteredText, setEnteredText] = useState('');
    const [capText, setCapText] = useState('');
    const [dailyText, setDailyText] = useState('');
    const cap = result.data?.[0];
    const imported = accountCaps.data ?? [];
    const enteredAt = fromLocalInput(enteredText) ?? now;
    const capValue = Number(capText);
    const dailyValue = Number(dailyText);
    const player = cap?.estimate?.scenarios.find(scenario => !scenario.sourceUrl);

    const logEntry = async () => {
        if (!characterId || !instance.trim()) return;
        const done = await runner.run(() => {
            log.workspaceId = Guid.parse(workspaceId) as never;
            log.characterId = Guid.parse(characterId) as never;
            log.instance = instance.trim();
            log.enteredAt = enteredAt;
            return log.execute();
        }, text.logFailed);
        if (done) setInstance('');
    };

    const saveCap = async () => {
        if (!validCap(capValue)) return;
        const done = await runner.run(() => {
            setCap.workspaceId = Guid.parse(workspaceId) as never;
            setCap.entriesPerHour = capValue;
            return setCap.execute();
        }, text.capFailed);
        if (done) setCapText('');
    };

    const saveDailyCap = async () => {
        if (!validCap(dailyValue)) return;
        const done = await runner.run(() => {
            setDailyCap.workspaceId = Guid.parse(workspaceId) as never;
            setDailyCap.entriesPerDay = dailyValue;
            return setDailyCap.execute();
        }, text.capFailed);
        if (done) setDailyText('');
    };

    return (
        <Paper variant='outlined' component='section' aria-labelledby='instance-tracker-title' sx={{ p: { xs: 1.5, sm: 2 }, display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography id='instance-tracker-title' variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.note}</Typography>
            {imported.length === 0 && <Typography color='text.secondary'>{text.none}</Typography>}
            {imported.map(account => (
                <Box key={`${account.source}:${account.accountAlias}`}>
                    <Typography>
                        {fillTemplate(text.account, { source: comparison.source(account.source.toString()), alias: account.accountAlias.toString().slice(-8) })}
                    </Typography>
                    <InstanceCapSummary estimate={account.estimate} />
                    {account.observedAt && <Typography variant='caption' color='text.secondary'>{fillTemplate(text.observed, { when: when(account.observedAt) })}</Typography>}
                </Box>
            ))}
            {cap && (
                <Box>
                    <Typography>{text.manualLog}</Typography>
                    <InstanceCapSummary estimate={cap.estimate} />
                </Box>
            )}
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', '& > .MuiTextField-root, & > .MuiButton-root': { width: { xs: '100%', sm: 'auto' } } }}>
                <TextField select size='small' label={text.character} value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 170 }}>
                    {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                </TextField>
                <TextField size='small' label={text.instance} value={instance} onChange={e => setInstance(e.target.value)} sx={{ minWidth: 200 }} slotProps={{ htmlInput: { maxLength: 96 } }} />
                <TextField size='small' type='datetime-local' label={text.enteredAt} value={enteredText} onChange={e => setEnteredText(e.target.value)} helperText={fillTemplate(text.enteredAtHint, { now: toLocalInput(now).replace('T', ' ') })} slotProps={{ inputLabel: { shrink: true } }} />
                <Button variant='contained' disabled={runner.busy || !characterId || !instance.trim()} onClick={logEntry}>{text.log}</Button>
            </Box>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', '& > .MuiTextField-root, & > .MuiButton-root': { width: { xs: '100%', sm: 'auto' } } }}>
                <TextField size='small' type='number' label={text.capLabel} value={capText} placeholder={player?.entriesPerHour?.toString()} onChange={e => setCapText(e.target.value)} helperText={text.capHint} slotProps={{ htmlInput: { min: 1, max: 100 } }} sx={{ minWidth: 220 }} />
                <Button variant='outlined' disabled={runner.busy || !validCap(capValue)} onClick={saveCap}>{text.saveCap}</Button>
                <TextField size='small' type='number' label={text.dailyCapLabel} value={dailyText} placeholder={player?.entriesPerDay?.toString()} onChange={e => setDailyText(e.target.value)} helperText={text.capHint} slotProps={{ htmlInput: { min: 1, max: 100 } }} sx={{ minWidth: 220 }} />
                <Button variant='outlined' disabled={runner.busy || !validCap(dailyValue)} onClick={saveDailyCap}>{text.saveDailyCap}</Button>
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Paper>
    );
};

const validCap = (value: number) => Number.isInteger(value) && value >= 1 && value <= 100;
