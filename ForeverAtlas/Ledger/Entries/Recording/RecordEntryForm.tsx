// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { RecordLedgerEntry } from './Recording';
import { CashDirection } from '../../CashDirection';
import { LedgerCategory } from '../../LedgerCategory';
import { categoryLabels } from '../../labels';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { fromLocalInput, parseGoldToCopper, toLocalInput } from '../../../Farming/money';

/** Manual entry of a cash movement that actually happened. */
export const RecordEntryForm = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const [command] = RecordLedgerEntry.use();
    const runner = useCommandRunner();
    const [characterId, setCharacterId] = useState('');
    const [direction, setDirection] = useState<CashDirection>(CashDirection.income);
    const [category, setCategory] = useState<LedgerCategory>(LedgerCategory.other);
    const [amountText, setAmountText] = useState('');
    const [whenText, setWhenText] = useState(() => toLocalInput(new Date()));
    const [description, setDescription] = useState('');
    const amount = parseGoldToCopper(amountText);
    const happenedAt = fromLocalInput(whenText);
    const valid = !!amount && !!happenedAt;

    const record = async () => {
        if (!valid) return;
        const done = await runner.run(() => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
            command.direction = direction;
            command.category = category;
            command.amount = amount as never;
            command.happenedAt = happenedAt!;
            command.description = (description.trim() || undefined) as never;
            return command.execute();
        }, 'The entry could not be recorded.');
        if (done) {
            setAmountText('');
            setDescription('');
        }
    };

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start' }}>
            <TextField select size='small' label='Character' value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 170 }}>
                <MenuItem value=''>Account</MenuItem>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            <TextField select size='small' label='Direction' value={direction} onChange={e => setDirection(Number(e.target.value) as CashDirection)} sx={{ minWidth: 130 }}>
                <MenuItem value={CashDirection.income}>Income</MenuItem>
                <MenuItem value={CashDirection.expense}>Expense</MenuItem>
            </TextField>
            <TextField select size='small' label='Category' value={category} onChange={e => setCategory(Number(e.target.value) as LedgerCategory)} sx={{ minWidth: 170 }}>
                {Object.entries(categoryLabels).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
            </TextField>
            <TextField size='small' label='Amount (g)' value={amountText} onChange={e => setAmountText(e.target.value)} error={!!amountText && !amount} sx={{ width: 140 }} helperText='For example 12.5' slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
            <TextField size='small' type='datetime-local' label='Happened (local time)' value={whenText} onChange={e => setWhenText(e.target.value)} error={!happenedAt} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size='small' label='Description' value={description} onChange={e => setDescription(e.target.value)} sx={{ flexGrow: 1, minWidth: 200 }} slotProps={{ htmlInput: { maxLength: 300 } }} />
            <Button variant='contained' disabled={runner.busy || !valid} onClick={record}>Record entry</Button>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};
