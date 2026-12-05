// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Box, Button, TextField, Typography } from '@mui/material';
import { stackedFormSx } from '../../../Design/responsive';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { watchlistText } from '../watchlistText';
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
    const text = useTranslation(watchlistText).threshold;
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
                ? { severity: 'success', text: belowValue === undefined && aboveValue === undefined ? text.cleared : text.saved }
                : { severity: 'error', text: result.isValid ? text.failed : text.refused });
        } catch {
            setMessage({ severity: 'error', text: text.failed });
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box component='form' onSubmit={save} sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography variant='body2' color='text.secondary'>{text.explanation}            </Typography>
            <Box sx={{ display: 'flex', gap: 1.5, alignItems: 'flex-start', flexWrap: 'wrap', ...stackedFormSx }}>
                <TextField size='small' label={text.belowLabel} placeholder={text.belowPlaceholder} value={below} onChange={event => setBelow(event.target.value)}
                    error={belowInvalid} helperText={belowInvalid ? text.invalidPrice : ' '} />
                <TextField size='small' label={text.aboveLabel} placeholder={text.abovePlaceholder} value={above} onChange={event => setAbove(event.target.value)}
                    error={aboveInvalid || crossed} helperText={aboveInvalid ? text.invalidPrice : crossed ? text.crossed : ' '} />
                <Button type='submit' variant='outlined' disabled={busy || belowInvalid || aboveInvalid || crossed}>{busy ? text.saving : text.save}</Button>
            </Box>
            {message && <Alert severity={message.severity} role='status'>{message.text}</Alert>}
        </Box>
    );
};
