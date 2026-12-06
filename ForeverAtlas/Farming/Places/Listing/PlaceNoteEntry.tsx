// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { Button, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { placeNotesText } from '../placeNotesText';
import type { PlaceNoteRow } from './Listing';

export const PlaceNoteEntry = ({ row, showZone = false }: { row: PlaceNoteRow; showZone?: boolean }) => {
    const text = useTranslation(placeNotesText);
    const [copied, setCopied] = useState<boolean>();
    const { zone, x, y, note } = row.details;
    const copy = async () => {
        if (!row.wayLine) return;
        try {
            await navigator.clipboard.writeText(row.wayLine);
            setCopied(true);
        } catch {
            setCopied(false);
        }
    };

    return (
        <Stack spacing={0.5} alignItems='flex-start'>
            {showZone && <Typography variant='subtitle2' sx={{ overflowWrap: 'anywhere' }}>{zone}</Typography>}
            <Typography variant='caption' color='text.secondary' aria-label={text.coordinates}>
                {text.x}: {x ?? ''} · {text.y}: {y ?? ''}
            </Typography>
            <Typography variant='body2' sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{note}</Typography>
            <ExportNotice audience={ExportAudience.Private} />
            <Button size='small' onClick={() => void copy()} disabled={!row.wayLine}>{text.copy}</Button>
            {!row.wayLine && <Typography variant='caption'>{text.copyBlocked}</Typography>}
            {copied !== undefined && row.wayLine && <Typography variant='caption' role='status'>{copied ? text.copyDone : text.copyFailed}</Typography>}
            {copied === false && row.wayLine && <TextField size='small' label={text.copy} value={row.wayLine} fullWidth
                slotProps={{ input: { readOnly: true } }} />}
        </Stack>
    );
};
