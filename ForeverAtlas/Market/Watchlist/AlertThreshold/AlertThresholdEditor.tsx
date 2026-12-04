// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Box, Button, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SetWatchlistAlertThreshold } from './AlertThreshold';
import { formatPrice, parsePrice } from '../../marketFormat';

export interface AlertThresholdEditorProps {
    workspaceId: string;
    marketKey: string;
    itemId: number;
    belowCopper?: number;
    aboveCopper?: number;
}

const asText = (copper?: number) => copper == null ? '' : formatPrice(copper);

/** Sets or clears the alert band of a watched item. Prices are typed as `12g 34s 56c` or as plain copper. */
export const AlertThresholdEditor = ({ workspaceId, marketKey, itemId, belowCopper, aboveCopper }: AlertThresholdEditorProps) => {
    const [command] = SetWatchlistAlertThreshold.use();
    const [below, setBelow] = useState(asText(belowCopper));
    const [above, setAbove] = useState(asText(aboveCopper));
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState<{ severity: 'success' | 'error'; text: string }>();

    const belowValue = below.trim() ? parsePrice(below) : undefined;
    const aboveValue = above.trim() ? parsePrice(above) : undefined;
    const belowInvalid = !!below.trim() && (belowValue === undefined || belowValue < 1);
    const aboveInvalid = !!above.trim() && (aboveValue === undefined || aboveValue < 1);
    const crossed = !belowInvalid && !aboveInvalid && belowValue !== undefined && aboveValue !== undefined && aboveValue <= belowValue;

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (belowInvalid || aboveInvalid || crossed) return;
        setBusy(true);
        setMessage(undefined);
        try {
            command.workspaceId = Guid.parse(workspaceId);
            command.marketKey = marketKey;
            command.itemId = itemId;
            command.belowCopper = belowValue as never;
            command.aboveCopper = aboveValue as never;
            const result = await command.execute();
            setMessage(result.isSuccess
                ? { severity: 'success', text: belowValue === undefined && aboveValue === undefined ? 'Alert cleared.' : 'Alert saved.' }
                : { severity: 'error', text: result.isValid ? 'The alert could not be saved.' : 'The alert was refused. Check the prices and that the item is still watched.' });
        } catch {
            setMessage({ severity: 'error', text: 'The alert could not be saved.' });
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box component='form' onSubmit={save} sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography variant='body2' color='text.secondary'>
                The alert is shown on the screener and here when the ask is at or beyond a bound. Leave a field empty for no alert on that side.
            </Typography>
            <Box sx={{ display: 'flex', gap: 1.5, alignItems: 'flex-start', flexWrap: 'wrap' }}>
                <TextField size='small' label='Alert at or below' placeholder='e.g. 4s 20c' value={below} onChange={event => setBelow(event.target.value)}
                    error={belowInvalid} helperText={belowInvalid ? 'Enter a price such as 1g 20s or 12000.' : ' '} />
                <TextField size='small' label='Alert at or above' placeholder='e.g. 1g 50s' value={above} onChange={event => setAbove(event.target.value)}
                    error={aboveInvalid || crossed} helperText={aboveInvalid ? 'Enter a price such as 1g 20s or 12000.' : crossed ? 'Must be above the lower price.' : ' '} />
                <Button type='submit' variant='outlined' disabled={busy || belowInvalid || aboveInvalid || crossed}>{busy ? 'Saving…' : 'Save alert'}</Button>
            </Box>
            {message && <Alert severity={message.severity} role='status'>{message.text}</Alert>}
        </Box>
    );
};
