// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SetItemReserve } from './Reserve';
import { useCommandRunner } from '../../../Design/useCommandRunner';

export interface ReserveEditorProps {
    workspaceId: Guid;
    itemId: number;
    quantity: number;
    earmark: string;
}

/**
 * Sets how many units of one item the workspace keeps back and what they are for. Zero with no label clears it.
 * Give it a key per item so the fields start from that item's reserve.
 */
export const ReserveEditor = ({ workspaceId, itemId, quantity, earmark }: ReserveEditorProps) => {
    const [command] = SetItemReserve.use();
    const [amount, setAmount] = useState(String(quantity));
    const [label, setLabel] = useState(earmark);
    const { busy, succeeded, errors, run } = useCommandRunner('The reserve could not be saved.');

    const parsed = Number(amount);
    const isValid = amount.trim() !== '' && Number.isInteger(parsed) && parsed >= 0 && parsed <= 1000000;

    const save = () => run(() => {
        command.workspaceId = workspaceId;
        command.itemId = itemId;
        command.quantity = parsed;
        command.earmark = label.trim();
        return command.execute();
    });

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'flex-start' }}>
                <TextField size='small' label='Keep in reserve' type='number' value={amount} onChange={event => setAmount(event.target.value)} error={!isValid} helperText={isValid ? 'Units not offered to plans' : 'A whole number from 0 to 1,000,000'} sx={{ width: 190 }} />
                <TextField size='small' label='Earmarked for' value={label} onChange={event => setLabel(event.target.value)} slotProps={{ htmlInput: { maxLength: 120 } }} sx={{ flex: '1 1 220px' }} />
                <Button variant='contained' onClick={save} disabled={busy || !isValid}>{busy ? 'Saving…' : 'Save reserve'}</Button>
            </Box>
            {succeeded && <Alert severity='success'>Reserve recorded. Totals update when it has been stored.</Alert>}
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
