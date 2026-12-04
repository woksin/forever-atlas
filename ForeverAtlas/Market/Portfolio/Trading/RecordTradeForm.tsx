// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { RecordManualTrade } from './Trading';
import { TradeSide } from '../TradeSide';
import { ReferenceMark } from '../ReferenceMark';
import { parsePrice } from '../../marketFormat';

export interface RecordTradeFormProps {
    workspaceId: string;
    marketKey: string;
    /** Items that can be chosen: the ones observed in this market. */
    items: ReferenceMark[];
}

/** Records a purchase or sale the user made in game. Fees are the user's own figure; no cut is assumed. */
export const RecordTradeForm = ({ workspaceId, marketKey, items }: RecordTradeFormProps) => {
    const [command] = RecordManualTrade.use();
    const [side, setSide] = useState(TradeSide.buy);
    const [itemId, setItemId] = useState('');
    const [quantity, setQuantity] = useState('');
    const [unitPrice, setUnitPrice] = useState('');
    const [fees, setFees] = useState('');
    const [note, setNote] = useState('');
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState<{ severity: 'success' | 'error'; text: string }>();

    const item = items.find(candidate => candidate.itemId.toString() === itemId);
    const quantityValue = /^\d+$/.test(quantity.trim()) ? Number(quantity.trim()) : undefined;
    const priceValue = parsePrice(unitPrice);
    const feesValue = fees.trim() ? parsePrice(fees) : 0;
    const quantityInvalid = !!quantity.trim() && (quantityValue === undefined || quantityValue < 1);
    const priceInvalid = !!unitPrice.trim() && (priceValue === undefined || priceValue < 1);
    const feesInvalid = feesValue === undefined;
    const ready = !!item && !!quantityValue && !!priceValue && !quantityInvalid && !priceInvalid && !feesInvalid;

    const record = async (event: FormEvent) => {
        event.preventDefault();
        if (!ready || !item) return;
        setBusy(true);
        setMessage(undefined);
        try {
            command.workspaceId = Guid.parse(workspaceId);
            command.marketKey = marketKey;
            command.itemId = item.itemId;
            command.itemName = item.itemName;
            command.side = side;
            command.quantity = quantityValue!;
            command.unitPriceCopper = priceValue!;
            command.feesCopper = feesValue ?? 0;
            command.note = (note.trim() || undefined) as never;
            const result = await command.execute();
            if (result.isSuccess) {
                setMessage({ severity: 'success', text: `${side === TradeSide.buy ? 'Purchase' : 'Sale'} recorded.` });
                setQuantity(''); setUnitPrice(''); setFees(''); setNote('');
            } else {
                setMessage({ severity: 'error', text: result.isValid ? 'The trade could not be recorded.' : 'The trade was refused. A sale cannot exceed what the position holds, and every amount must be positive.' });
            }
        } catch {
            setMessage({ severity: 'error', text: 'The trade could not be recorded.' });
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box component='form' onSubmit={record} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography variant='body2' color='text.secondary'>
                Enter what you actually paid or received. For a sale, put the auction-house cut and any lost deposit in Fees: no rate is assumed for you.
            </Typography>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'flex-start' }}>
                <ToggleButtonGroup size='small' exclusive value={side} onChange={(_, next: TradeSide | null) => { if (next) setSide(next); }} aria-label='Trade side'>
                    <ToggleButton value={TradeSide.buy}>Bought</ToggleButton>
                    <ToggleButton value={TradeSide.sell}>Sold</ToggleButton>
                </ToggleButtonGroup>
                <TextField select size='small' label='Item' value={itemId} onChange={event => setItemId(event.target.value)} sx={{ minWidth: 260 }} helperText=' '>
                    {[...items].sort((a, b) => a.itemName.localeCompare(b.itemName)).map(candidate => (
                        <MenuItem key={candidate.itemId} value={candidate.itemId.toString()}>{candidate.itemName} (#{candidate.itemId})</MenuItem>
                    ))}
                </TextField>
                <TextField size='small' label='Quantity' value={quantity} onChange={event => setQuantity(event.target.value)} sx={{ width: 120 }}
                    error={quantityInvalid} helperText={quantityInvalid ? 'Whole units, at least 1.' : ' '} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
                <TextField size='small' label='Unit price' placeholder='e.g. 4s 20c' value={unitPrice} onChange={event => setUnitPrice(event.target.value)} sx={{ width: 160 }}
                    error={priceInvalid} helperText={priceInvalid ? 'Such as 1g 20s or 12000.' : ' '} />
                <TextField size='small' label='Fees (total)' placeholder='optional' value={fees} onChange={event => setFees(event.target.value)} sx={{ width: 160 }}
                    error={feesInvalid} helperText={feesInvalid ? 'Such as 20s or 2000.' : ' '} />
                <TextField size='small' label='Note' value={note} onChange={event => setNote(event.target.value)} sx={{ minWidth: 200 }} helperText=' ' slotProps={{ htmlInput: { maxLength: 500 } }} />
                <Button type='submit' variant='contained' disabled={busy || !ready}>{busy ? 'Recording…' : 'Record trade'}</Button>
            </Box>
            {message && <Alert severity={message.severity} role='status'>{message.text}</Alert>}
        </Box>
    );
};
