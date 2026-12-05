// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { ledgerText } from '../../ledgerText';
import { useLedgerLabels } from '../../useLedgerLabels';
import { RecordLedgerEntry } from './Recording';
import { CashDirection } from '../../CashDirection';
import { LedgerCategory } from '../../LedgerCategory';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { fromLocalInput, parseGoldToCopper, toLocalInput } from '../../../Farming/money';
import { stackedFormSx } from '../../../Design/responsive';

interface RecordEntryFormProps {
    workspaceId: string;
    characters: CharacterNames;
    initialCharacterId?: string;
    autoFocus?: boolean;
    onSaved?: () => void;
}

/** Manual entry of a cash movement that actually happened. */
export const RecordEntryForm = ({ workspaceId, characters, initialCharacterId = '', autoFocus, onSaved }: RecordEntryFormProps) => {
    const { record: text } = useTranslation(ledgerText);
    const { categoryLabels } = useLedgerLabels();
    const [command] = RecordLedgerEntry.use();
    const runner = useCommandRunner();
    const [characterId, setCharacterId] = useState(initialCharacterId);
    const [direction, setDirection] = useState<CashDirection>(CashDirection.income);
    const [category, setCategory] = useState<LedgerCategory>(LedgerCategory.other);
    const [amountText, setAmountText] = useState('');
    const [whenText, setWhenText] = useState(() => toLocalInput(new Date()));
    const [description, setDescription] = useState('');
    const amount = parseGoldToCopper(amountText);
    const happenedAt = fromLocalInput(whenText);
    const [recorded, setRecorded] = useState(false);
    const valid = !!amount && !!happenedAt;

    const record = async () => {
        if (!valid) return;
        setRecorded(false);
        const done = await runner.run(() => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
            command.direction = direction;
            command.category = category;
            command.amount = amount as never;
            command.happenedAt = happenedAt!;
            command.description = (description.trim() || undefined) as never;
            return command.execute();
        }, text.failed);
        if (done) {
            setRecorded(true);
            setAmountText('');
            setDescription('');
            onSaved?.();
        }
    };

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', ...stackedFormSx }}>
            <TextField select size='small' label={text.character} value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 170 }}>
                <MenuItem value=''>{text.account}</MenuItem>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            <TextField select size='small' label={text.direction} value={direction} onChange={e => setDirection(Number(e.target.value) as CashDirection)} sx={{ minWidth: 130 }}>
                <MenuItem value={CashDirection.income}>{text.income}</MenuItem>
                <MenuItem value={CashDirection.expense}>{text.expense}</MenuItem>
            </TextField>
            <TextField select size='small' label={text.category} value={category} onChange={e => setCategory(Number(e.target.value) as LedgerCategory)} sx={{ minWidth: 170 }}>
                {Object.entries(categoryLabels).filter(([value]) => Number(value) !== LedgerCategory.gdkp).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
            </TextField>
            <TextField autoFocus={autoFocus} size='small' label={text.amount} value={amountText} onChange={e => setAmountText(e.target.value)} error={!!amountText && !amount} sx={{ width: 140 }} helperText={text.amountHelp} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
            <TextField size='small' type='datetime-local' label={text.happened} value={whenText} onChange={e => setWhenText(e.target.value)} error={!happenedAt} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField size='small' label={text.description} value={description} onChange={e => setDescription(e.target.value)} sx={{ flexGrow: 1, minWidth: 200 }} slotProps={{ htmlInput: { maxLength: 300 } }} />
            <Button variant='contained' disabled={runner.busy || !valid} onClick={record}>{text.submit}</Button>
            <Typography role='status' variant='body2' sx={{ width: '100%' }}>{recorded ? text.recorded : ''}</Typography>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};
