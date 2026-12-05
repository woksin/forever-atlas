// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Paper, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { OpportunityBookView } from './Lab';
import { useLabFormat } from './useLabFormat';

export const BookDepth = ({ book }: { book: OpportunityBookView }) => {
    const { text, format, ask, copper, quantity } = useLabFormat();
    const wholeLots = book.executionMode === 'WholeLotOnly';
    return <Stack spacing={1}>
        <Typography variant='h6' component='h2'>{text.depth}</Typography>
        <TableContainer component={Paper} variant='outlined'>
            <Table size='small' aria-label={text.depth} sx={scrollTableSx}>
                <TableHead><TableRow>
                    <TableCell>{text.unitAsk}</TableCell>
                    {wholeLots && <TableCell>{text.lot}</TableCell>}
                    <TableCell align='right'>{text.units}</TableCell>
                    <TableCell align='right'>{text.total}</TableCell>
                    <TableCell align='right'>{text.cumulative}</TableCell>
                </TableRow></TableHead>
                <TableBody>{book.rows.map((row, index) => <TableRow key={row.lotId ?? index}>
                    <TableCell component='th' scope='row'>{ask(row.unitAsk)}</TableCell>
                    {wholeLots && <TableCell>{row.lotId ?? '—'}</TableCell>}
                    <TableCell align='right'>{quantity(row.quantity)}</TableCell>
                    <TableCell align='right'>{copper(row.totalCopper)}</TableCell>
                    <TableCell align='right'>{copper(row.cumulativeCopper)}</TableCell>
                </TableRow>)}</TableBody>
            </Table>
        </TableContainer>
        <Typography variant='caption' color='text.secondary'>{text.depthNote}</Typography>
        {wholeLots && <Typography variant='caption' color='text.secondary'>
            {format.fill(text.bidOnly, { count: quantity(book.bidOnlyListings) })}
        </Typography>}
    </Stack>;
};
