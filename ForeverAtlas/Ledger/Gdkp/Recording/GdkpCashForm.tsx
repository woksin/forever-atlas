// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { stackedFormSx } from '../../../Design/responsive';
import { parseGoldToCopper, toLocalInput } from '../../../Farming/money';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { CashDirection } from '../../CashDirection';
import { gdkpText } from '../gdkpText';
import type { GdkpCashRow } from '../Listing/Listing';
import { RecordGdkpCash } from './Recording';
import { ReviseGdkpCash } from '../Revising/Revising';

interface GdkpCashFormProps {
    workspaceId: string;
    characters: CharacterNames;
    initialCharacterId?: string;
    entry?: GdkpCashRow;
    close?: () => void;
}

const CharacterPicker = ({ characters, value, change }: { characters: CharacterNames; value: string; change: (value: string) => void }) => {
    const text = useTranslation(gdkpText);
    const missing = value && !characters.options.some(option => option.id === value);
    return (
        <TextField select size='small' label={text.character} value={value} onChange={event => change(event.target.value)} sx={{ minWidth: 170 }}>
            <MenuItem value=''>{text.account}</MenuItem>
            {missing && <MenuItem value={value}>{characters.nameOf(value)}</MenuItem>}
            {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
        </TextField>
    );
};

const goldInput = (copper: number) => (copper / 10000).toFixed(4).replace(/\.?0+$/, '');
const validCopper = (amount: number | undefined): amount is number => amount !== undefined && amount > 0 && amount <= 10_000_000_000;

export const GdkpCashForm = ({ workspaceId, characters, initialCharacterId, entry, close }: GdkpCashFormProps) => {
    const text = useTranslation(gdkpText);
    const [record] = RecordGdkpCash.use();
    const [revise] = ReviseGdkpCash.use();
    const runner = useCommandRunner();
    const [raid, setRaid] = useState(entry?.raid ?? '');
    const [raidDate, setRaidDate] = useState(() => entry?.raidDate ?? toLocalInput(new Date()).slice(0, 10));
    const [characterId, setCharacterId] = useState(entry ? entry.characterId?.toString() ?? '' : initialCharacterId ?? '');
    const [direction, setDirection] = useState(entry?.direction ?? CashDirection.income);
    const [gold, setGold] = useState(entry ? goldInput(entry.copper) : '');
    const [saved, setSaved] = useState(false);
    const amount = parseGoldToCopper(gold);
    const validAmount = validCopper(amount);
    const valid = !!raid.trim() && /^\d{4}-\d{2}-\d{2}$/.test(raidDate) && validAmount;

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!valid || runner.busy) return;
        setSaved(false);
        const done = await runner.run(() => {
            const command = entry ? revise : record;
            if (entry) revise.entryId = entry.id as never;
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
            command.raid = raid.trim() as never;
            command.raidDate = raidDate as never;
            command.direction = direction;
            command.amount = amount as never;
            return command.execute();
        }, text.saveFailed);
        if (!done) return;
        if (close) close();
        else {
            setSaved(true);
            setGold('');
        }
    };

    return (
        <Box component='form' aria-label={entry ? text.editTitle : text.add} onSubmit={submit} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', ...stackedFormSx }}>
            <TextField autoFocus={!!entry} size='small' label={text.raid} value={raid} onChange={event => setRaid(event.target.value)} required slotProps={{ htmlInput: { maxLength: 120 } }} />
            <TextField size='small' label={text.date} type='date' value={raidDate} onChange={event => setRaidDate(event.target.value)} required slotProps={{ inputLabel: { shrink: true } }} />
            <CharacterPicker characters={characters} value={characterId} change={setCharacterId} />
            <TextField select size='small' label={text.direction} value={direction} onChange={event => setDirection(Number(event.target.value) as CashDirection)}>
                <MenuItem value={CashDirection.income}>{text.received}</MenuItem>
                <MenuItem value={CashDirection.expense}>{text.paid}</MenuItem>
            </TextField>
            <TextField required size='small' label={text.amount} value={gold} onChange={event => setGold(event.target.value)} error={!!gold && !validAmount}
                helperText={text.amountHint} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
            <Button type='submit' variant='contained' disabled={!valid || runner.busy}>{entry ? text.save : text.add}</Button>
            {close && <Button disabled={runner.busy} onClick={close}>{text.cancel}</Button>}
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
            {saved && <Typography role='status' variant='body2' sx={{ width: '100%' }}>{text.saved}</Typography>}
        </Box>
    );
};
