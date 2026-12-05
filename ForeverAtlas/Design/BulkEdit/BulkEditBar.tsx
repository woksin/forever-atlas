// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Paper, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { bulkEditText } from './bulkEditText';

/** Shown while rows are ticked: how many, the bulk actions of the screen, and a way out. */
export const BulkEditBar = ({ count, onClear, children }: { count: number; onClear: () => void; children: ReactNode }) => {
    const text = useTranslation(bulkEditText);
    const { fill } = useMessageFormat();
    if (count === 0) return null;
    return (
        <Paper variant='outlined' component='section' aria-label={text.barLabel}
            sx={{ p: 1, display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
            <Typography role='status' sx={{ mr: 1 }}>{fill(text.selected, { count })}</Typography>
            {children}
            <Button size='small' onClick={onClear}>{text.clear}</Button>
        </Paper>
    );
};
