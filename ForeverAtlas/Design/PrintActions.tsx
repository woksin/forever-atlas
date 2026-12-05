// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, TextField, Typography } from '@mui/material';
import { printText } from './printText';

/**
 * "Print" and "Copy as text" for one screen. The text is the screen's own figures with their ages and labels.
 * Omit `text` to offer printing only (the screen already has its own text export). The bar itself is not printed.
 */
export const PrintActions = ({ text, print = true }: { text?: string; print?: boolean }) => {
    const labels = useTranslation(printText);
    const [status, setStatus] = useState<'copied' | 'copyFailed'>();
    const copy = async () => {
        try {
            await navigator.clipboard.writeText(text ?? '');
            setStatus('copied');
        } catch {
            setStatus('copyFailed');
        }
    };
    return (
        <Box className='atlas-no-print' sx={{ display: 'flex', flexDirection: 'column', gap: 0.5, alignItems: 'flex-start' }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                {print && <Button size='small' variant='outlined' onClick={() => window.print()}>{labels.print}</Button>}
                {text !== undefined && <Button size='small' variant='outlined' disabled={!text} onClick={copy}>{labels.copyText}</Button>}
            </Box>
            {print && <Typography variant='caption' color='text.secondary'>{labels.hint}</Typography>}
            {status && <Typography variant='body2' role='status'>{labels[status]}</Typography>}
            {status === 'copyFailed' && text && <TextField className='atlas-copy-fallback' label={labels.textLabel} multiline maxRows={8} fullWidth size='small' value={text} slotProps={{ input: { readOnly: true } }} />}
        </Box>
    );
};
