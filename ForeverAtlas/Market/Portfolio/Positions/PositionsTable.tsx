// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { PositionsInMarket } from './Positions';
import { ReferenceMark } from '../ReferenceMark';
import { QueryState } from '../../../Design/QueryState';
import { FreshnessChip } from '../../MarketChips';
import { formatPrice, formatQuantity } from '../../marketFormat';

export interface PositionsTableProps {
    workspaceId: string;
    marketKey: string;
    marks: ReferenceMark[];
}

const numeric = { fontVariantNumeric: 'tabular-nums' } as const;

const Signed = ({ copper }: { copper?: number }) => (
    <Typography variant='body2' component='span' sx={{ ...numeric, color: copper == null || copper === 0 ? 'text.secondary' : copper > 0 ? 'success.main' : 'error.main' }}>
        {copper == null ? 'Unknown' : `${copper > 0 ? '+' : ''}${formatPrice(copper)}`}
    </Typography>
);

/**
 * Positions built from manual trade entries. Realized profit is a fact from those entries; the unrealized mark is an estimate
 * against a reference price and is kept in separate columns and a separate total.
 */
export const PositionsTable = ({ workspaceId, marketKey, marks }: PositionsTableProps) => {
    const [result] = PositionsInMarket.use({ workspaceId: Guid.parse(workspaceId), marketKey });
    const markOf = new Map(marks.map(mark => [mark.itemId, mark]));
    const rows = [...result.data].sort((a, b) => a.itemName.localeCompare(b.itemName)).map(position => {
        const mark = markOf.get(position.itemId);
        const held = position.quantity > 0;
        // Per-row presentation arithmetic in whole copper. Without a reference the mark is unknown, never zero.
        const markValue = held && mark?.referenceCopper != null ? position.quantity * mark.referenceCopper : undefined;
        return { position, mark, held, markValue, unrealized: markValue === undefined ? undefined : markValue - position.costBasisCopper };
    });

    const realizedTotal = rows.reduce((sum, row) => sum + row.position.realizedProfitCopper, 0);
    const basisTotal = rows.reduce((sum, row) => sum + row.position.costBasisCopper, 0);
    const heldRows = rows.filter(row => row.held);
    const unmarked = heldRows.filter(row => row.unrealized === undefined).length;
    const unrealizedKnown = heldRows.reduce((sum, row) => sum + (row.unrealized ?? 0), 0);
    const anyFixture = heldRows.some(row => row.mark?.isFixture);

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={rows.length === 0} emptyMessage='No trades recorded in this market yet.'>
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                    <Paper variant='outlined' sx={{ p: 1.5, flex: '1 1 220px' }}>
                        <Typography variant='caption' color='text.secondary' component='div'>Realized profit — from your entries</Typography>
                        <Typography variant='h6' component='div'><Signed copper={realizedTotal} /></Typography>
                        <Typography variant='caption' color='text.secondary'>Net proceeds minus the cost basis of what was sold.</Typography>
                    </Paper>
                    <Paper variant='outlined' sx={{ p: 1.5, flex: '1 1 220px' }}>
                        <Typography variant='caption' color='text.secondary' component='div'>Capital tied up — cost basis held</Typography>
                        <Typography variant='h6' component='div' sx={numeric}>{formatPrice(basisTotal)}</Typography>
                        <Typography variant='caption' color='text.secondary'>Weighted-average cost of the units still held.</Typography>
                    </Paper>
                    <Paper variant='outlined' sx={{ p: 1.5, flex: '1 1 220px' }}>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                            <Typography variant='caption' color='text.secondary'>Unrealized mark</Typography>
                            <Chip size='small' variant='outlined' label='ESTIMATE' />
                            {anyFixture && <Chip size='small' color='warning' label='FIXTURE PRICES' />}
                        </Box>
                        <Typography variant='h6' component='div'>{heldRows.length === 0 ? '—' : unmarked === heldRows.length ? 'Unknown' : <Signed copper={unrealizedKnown} />}</Typography>
                        <Typography variant='caption' color='text.secondary'>
                            Against the 7-day reference median; not a sale price and before any fees.
                            {unmarked > 0 && unmarked < heldRows.length ? ` Excludes ${unmarked} position(s) without a reference price.` : ''}
                        </Typography>
                    </Paper>
                </Box>
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label='Positions'>
                        <TableHead>
                            <TableRow>
                                <TableCell>Item</TableCell>
                                <TableCell align='right'>Held</TableCell>
                                <TableCell align='right'>Average cost</TableCell>
                                <TableCell align='right'>Cost basis</TableCell>
                                <TableCell align='right'>Realized (fact)</TableCell>
                                <TableCell align='right'>Reference (estimate)</TableCell>
                                <TableCell align='right'>Unrealized (estimate)</TableCell>
                                <TableCell>Reference age</TableCell>
                                <TableCell align='right'>Bought / sold</TableCell>
                                <TableCell align='right'>Fees entered</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {rows.map(({ position, mark, held, unrealized }) => (
                                <TableRow key={position.id.toString()}>
                                    <TableCell>{position.itemName} <Typography variant='caption' color='text.secondary'>#{position.itemId}</Typography></TableCell>
                                    <TableCell align='right' sx={numeric}>{formatQuantity(position.quantity)}</TableCell>
                                    <TableCell align='right' sx={numeric}>{held ? formatPrice(Math.round(position.costBasisCopper / position.quantity)) : '—'}</TableCell>
                                    <TableCell align='right' sx={numeric}>{held ? formatPrice(position.costBasisCopper) : '—'}</TableCell>
                                    <TableCell align='right'><Signed copper={position.realizedProfitCopper} /></TableCell>
                                    <TableCell align='right' sx={numeric}>{held ? (mark?.referenceCopper != null ? formatPrice(mark.referenceCopper) : 'Unknown') : '—'}</TableCell>
                                    <TableCell align='right'>{held ? <Signed copper={unrealized} /> : '—'}</TableCell>
                                    <TableCell>{held && mark?.referenceCopper != null ? <FreshnessChip observedAt={mark.observedAt} /> : '—'}</TableCell>
                                    <TableCell align='right' sx={numeric}>{formatQuantity(position.boughtQuantity)} / {formatQuantity(position.soldQuantity)}</TableCell>
                                    <TableCell align='right' sx={numeric}>{formatPrice(position.totalFeesCopper)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
                <Typography variant='caption' color='text.secondary'>
                    Cost basis method: weighted average. Positions come only from trades you enter here; nothing is read from the game or bought, posted or cancelled for you.
                </Typography>
            </Box>
        </QueryState>
    );
};
