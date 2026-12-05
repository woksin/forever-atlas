// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from './CardTable';
import { chartText } from './chartText';
import { fillTemplate } from '../Localization/fillTemplate';

export interface ChartAlternativeProps {
    /** What the chart shows; names the group and the table. */
    label: string;
    /** The text summary (see `summarizeSeries`). Always visible, so it works for screen readers and at any zoom. */
    summary: string;
    /** Column headings of the table of the points the chart draws. */
    columns: readonly string[];
    /** One array of already formatted cells per drawn point. */
    rows: readonly (readonly string[])[];
    /** Text added after the summary, for example the forecast range or a note about gaps. */
    note?: string;
    children: ReactNode;
}

/** Rows rendered at most; the latest ones are kept. */
const maxRows = 200;

/**
 * Wraps a chart with a text summary and a keyboard-reachable "show as table" toggle. The chart keeps its own
 * `role='img'` label; the group is described by the summary.
 */
export const ChartAlternative = ({ label, summary, columns, rows, note, children }: ChartAlternativeProps) => {
    const text = useTranslation(chartText);
    const [showTable, setShowTable] = useState(false);
    const id = useId();
    const summaryId = `${id}-summary`;
    const tableId = `${id}-table`;
    const shown = rows.slice(-maxRows);

    return (
        <Box role='group' aria-label={label} aria-describedby={summaryId} sx={{ display: 'flex', flexDirection: 'column', gap: 1, minWidth: 0 }}>
            {children}
            <Typography id={summaryId} variant='body2'>{summary}{note ? ` ${note}` : ''}</Typography>
            {rows.length > 0 && (
                <Button size='small' variant='outlined' sx={{ alignSelf: 'flex-start' }} aria-pressed={showTable} aria-expanded={showTable} aria-controls={tableId}
                    onClick={() => setShowTable(previous => !previous)}>
                    {showTable ? text.hideTable : text.showTable}
                </Button>
            )}
            <div id={tableId}>
                {showTable && (
                    <>
                        <TableContainer tabIndex={0} aria-label={fillTemplate(text.tableOf, { label })}>
                            <CardTable size='small'>
                                <TableHead><TableRow>{columns.map(column => <TableCell key={column} scope='col'>{column}</TableCell>)}</TableRow></TableHead>
                                <TableBody>
                                    {shown.map((row, index) => (
                                        <TableRow key={index}>
                                            {row.map((cell, cellIndex) => cellIndex === 0
                                                ? <TableCell key={cellIndex} component='th' scope='row'>{cell}</TableCell>
                                                : <TableCell key={cellIndex}>{cell}</TableCell>)}
                                        </TableRow>
                                    ))}
                                </TableBody>
                            </CardTable>
                        </TableContainer>
                        {rows.length > shown.length && <Typography variant='caption' color='text.secondary'>{fillTemplate(text.tableLimit, { shown: shown.length, total: rows.length })}</Typography>}
                    </>
                )}
            </div>
        </Box>
    );
};
