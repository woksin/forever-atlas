// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SetItemReserve } from './Reserve';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { inventoryText } from '../../inventoryText';
import { stackedFormSx } from '../../../Design/responsive';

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
    const { reserve: text, common } = useTranslation(inventoryText);
    const [command] = SetItemReserve.use();
    const [amount, setAmount] = useState(String(quantity));
    const [label, setLabel] = useState(earmark);
    const { busy, succeeded, errors, run } = useCommandRunner(text.saveFailed);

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
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'flex-start', ...stackedFormSx }}>
                <TextField size='small' label={text.amountLabel} type='number' value={amount} onChange={event => setAmount(event.target.value)} error={!isValid} helperText={isValid ? text.amountHelp : text.amountInvalid} sx={{ width: { xs: '100%', sm: 190 } }} />
                <TextField size='small' label={text.earmarkLabel} value={label} onChange={event => setLabel(event.target.value)} slotProps={{ htmlInput: { maxLength: 120 } }} sx={{ flex: '1 1 220px' }} />
                <Button variant='contained' onClick={save} disabled={busy || !isValid}>{busy ? common.saving : text.save}</Button>
            </Box>
            {succeeded && <Alert severity='success'>{text.recorded}</Alert>}
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};
