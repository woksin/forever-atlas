// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Paper, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { BulkSelection } from './bulkEdit';
import { bulkEditText } from './bulkEditText';

/** Selects the shown rows and displays the actions available for the current selection. */
export const BulkEditBar = ({ count, selection, shown, children }: { count: number; selection: BulkSelection; shown: readonly string[]; children: ReactNode }) => {
    const text = useTranslation(bulkEditText);
    const { fill } = useMessageFormat();
    if (shown.length === 0) return null;
    return (
        <Paper variant='outlined' component='section' aria-label={text.barLabel}
            sx={{ p: 1, display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
            <Button size='small' onClick={() => selection.select(shown)} disabled={shown.every(selection.has)}>{text.chooseAllShown}</Button>
            {count > 0 && <>
                <Typography role='status' sx={{ mr: 1 }}>{fill(text.selected, { count })}</Typography>
                {children}
                <Button size='small' onClick={selection.clear}>{text.clear}</Button>
            </>}
        </Paper>
    );
};
