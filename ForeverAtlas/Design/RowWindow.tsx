// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Typography } from '@mui/material';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { designText } from './designText';

/** Rows a long table puts in the document at first, and adds per request (ADR 0197). */
export const rowWindowSize = 200;

export interface RowWindow<T> {
    /** The rows to render now. */
    shown: T[];
    /** How many rows there are in all, rendered or not. */
    total: number;
    showMore: () => void;
}

/**
 * Keeps a long table to a bounded number of rendered rows. It only decides what is drawn: callers filter, sort
 * and total over the full list first, so a search still finds every row and no figure is computed from a cut list.
 */
export const useRowWindow = <T,>(rows: T[], pageSize = rowWindowSize, scope = ''): RowWindow<T> => {
    const key = `${scope}:${pageSize}`;
    const [position, setPosition] = useState({ key, limit: pageSize });
    if (position.key !== key) setPosition({ key, limit: pageSize });
    const limit = position.key === key ? position.limit : pageSize;
    return {
        shown: rows.length > limit ? rows.slice(0, limit) : rows,
        total: rows.length,
        showMore: () => setPosition(current => ({ key, limit: (current.key === key ? current.limit : pageSize) + pageSize })),
    };
};

/** Says how many rows are drawn out of how many exist, and offers the next ones. Renders nothing when all are drawn. */
export const RowWindowFooter = <T,>({ rows }: { rows: RowWindow<T> }) => {
    const { rowWindow } = useTranslation(designText);
    const format = useMessageFormat();
    if (rows.shown.length >= rows.total) return null;
    return (
        <Box role='status' sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1, mt: 1 }}>
            <Typography variant='body2' color='text.secondary'>
                {format.fill(rowWindow.showing, { shown: rows.shown.length, total: rows.total })}
            </Typography>
            <Button size='small' onClick={rows.showMore}>{rowWindow.more}</Button>
        </Box>
    );
};
