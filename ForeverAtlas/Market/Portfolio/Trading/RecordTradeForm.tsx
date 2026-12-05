// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material';
import { stackedFormSx } from '../../../Design/responsive';
import { Guid } from '@cratis/fundamentals';
import { RecordManualTrade } from './Trading';
import { TradeSide } from '../TradeSide';
import { ReferenceMark } from '../ReferenceMark';
import { parsePrice } from '../../marketFormat';
import { usePortfolioLabels } from '../usePortfolioLabels';

export interface RecordTradeFormProps {
    workspaceId: string;
    marketKey: string;
    /** Items that can be chosen: the ones observed in this market. */
    items: ReferenceMark[];
}

/** Records a purchase or sale the user made in game. Fees are the user's own figure; no cut is assumed. */
export const RecordTradeForm = ({ workspaceId, marketKey, items }: RecordTradeFormProps) => {
    const { text: portfolioLabels, format } = usePortfolioLabels();
    const text = portfolioLabels.trade;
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
                setMessage({ severity: 'success', text: side === TradeSide.buy ? text.purchaseRecorded : text.saleRecorded });
                setQuantity(''); setUnitPrice(''); setFees(''); setNote('');
            } else {
                setMessage({ severity: 'error', text: result.isValid ? text.failed : text.refused });
            }
        } catch {
            setMessage({ severity: 'error', text: text.failed });
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box component='form' onSubmit={record} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography variant='body2' color='text.secondary'>{text.explanation}            </Typography>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'flex-start', ...stackedFormSx }}>
                <ToggleButtonGroup size='small' exclusive value={side} onChange={(_, next: TradeSide | null) => { if (next) setSide(next); }} aria-label={text.side}>
                    <ToggleButton value={TradeSide.buy}>{text.bought}</ToggleButton>
                    <ToggleButton value={TradeSide.sell}>{text.sold}</ToggleButton>
                </ToggleButtonGroup>
                <TextField select size='small' label={text.item} value={itemId} onChange={event => setItemId(event.target.value)} sx={{ minWidth: { sm: 260 } }} helperText=' '>
                    {[...items].sort((a, b) => a.itemName.localeCompare(b.itemName)).map(candidate => (
                        <MenuItem key={candidate.itemId} value={candidate.itemId.toString()}>{format.fill(text.itemOption, { item: candidate.itemName, id: candidate.itemId })}</MenuItem>
                    ))}
                </TextField>
                <TextField size='small' label={text.quantity} value={quantity} onChange={event => setQuantity(event.target.value)} sx={{ width: 120 }}
                    error={quantityInvalid} helperText={quantityInvalid ? text.quantityInvalid : ' '} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
                <TextField size='small' label={text.unitPrice} placeholder={text.unitPricePlaceholder} value={unitPrice} onChange={event => setUnitPrice(event.target.value)} sx={{ width: 160 }}
                    error={priceInvalid} helperText={priceInvalid ? text.priceInvalid : ' '} />
                <TextField size='small' label={text.fees} placeholder={text.feesPlaceholder} value={fees} onChange={event => setFees(event.target.value)} sx={{ width: 160 }}
                    error={feesInvalid} helperText={feesInvalid ? text.feesInvalid : ' '} />
                <TextField size='small' label={text.note} value={note} onChange={event => setNote(event.target.value)} sx={{ minWidth: 200 }} helperText=' ' slotProps={{ htmlInput: { maxLength: 500 } }} />
                <Button type='submit' variant='contained' disabled={busy || !ready}>{busy ? text.recording : text.record}</Button>
            </Box>
            {message && <Alert severity={message.severity} role='status'>{message.text}</Alert>}
        </Box>
    );
};
