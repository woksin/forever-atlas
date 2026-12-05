// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, Link, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { AccountCapsInWorkspace } from './Observing/Observing';
import { HourlyCapInWorkspace, LogInstanceEntry, SetInstanceEntryCap } from './index';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { formatInstant, fromLocalInput, toLocalInput } from '../../Farming/money';
import { agendaText } from '../agendaText';
import { fillTemplate } from '../../Localization/fillTemplate';

/** Observed entries by account, with a separate manual log and a user-configured limit. */
export const InstanceTracker = ({ workspaceId, characters, now }: { workspaceId: string; characters: CharacterNames; now: Date }) => {
    const [result] = HourlyCapInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [accountCaps] = AccountCapsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [log] = LogInstanceEntry.use();
    const [setCap] = SetInstanceEntryCap.use();
    const runner = useCommandRunner();
    const { instances: text, until } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const when = (value: Date | string | undefined) => formatInstant(value, until.unknown, locale);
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
        }, text.logFailed);
        if (done) setInstance('');
    };

    const saveCap = async () => {
        if (!capValid) return;
        const done = await runner.run(() => {
            setCap.workspaceId = Guid.parse(workspaceId) as never;
            setCap.entriesPerHour = capValue;
            return setCap.execute();
        }, text.capFailed);
        if (done) setCapText('');
    };

    return (
        <Paper variant='outlined' component='section' aria-labelledby='instance-tracker-title' sx={{ p: { xs: 1.5, sm: 2 }, display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography id='instance-tracker-title' variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.note}</Typography>
            {imported.length === 0 && <Typography color='text.secondary'>{text.none}</Typography>}
            {imported.map(account => (
                <Box key={`${account.source}:${account.accountAlias}`}>
                    <Typography>
                        {fillTemplate(text.account, { source: account.source === 'nova-instance-tracker' ? text.sourceNova : account.source === 'alts-forever' ? text.sourceAlts : text.sourceAtlas, alias: account.accountAlias.slice(-8) })}
                    </Typography>
                    <Typography>{fillTemplate(text.thisHour, { entries: account.entriesInLastHour, cap: account.capPerHour })}</Typography>
                    <Typography color='text.secondary'>
                        {account.nextSlotAt ? fillTemplate(text.nextSlot, { when: when(account.nextSlotAt) }) : text.belowCap}
                        {account.observedAt && fillTemplate(text.observed, { when: when(account.observedAt) })}
                    </Typography>
                </Box>
            ))}
            {cap && (
                <Box>
                    <Typography>
                        {fillTemplate(text.manualLog, { entries: cap.entriesInLastHour, cap: cap.capPerHour })}
                    </Typography>
                    <Typography color='text.secondary'>
                        {cap.nextSlotAt ? fillTemplate(text.nextSlot, { when: when(cap.nextSlotAt) }) : text.belowCap}
                    </Typography>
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
                <TextField size='small' type='number' label={text.capLabel} value={capText} placeholder={cap?.capPerHour.toString()} onChange={e => setCapText(e.target.value)} helperText={text.capHint} slotProps={{ htmlInput: { min: 1, max: 100 } }} sx={{ minWidth: 220 }} />
                <Button variant='outlined' disabled={runner.busy || !capValid} onClick={saveCap}>{text.saveCap}</Button>
            </Box>
            <Typography color='text.secondary'>
                {text.defaultCapBefore}<Link href='https://github.com/KadmaiDev/AltsForever/blob/21735c9fa6f7463d38864c19f980a8fa17f1706e/README.md'>{text.defaultCapLink}</Link>{text.defaultCapAfter}
            </Typography>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Paper>
    );
};
