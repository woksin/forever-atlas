// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { Guid } from '@cratis/fundamentals';
import { PositionsInMarket } from './Positions';
import { ReferenceMark } from '../ReferenceMark';
import { QueryState } from '../../../Design/QueryState';
import { FreshnessChip } from '../../MarketChips';
import { usePortfolioLabels } from '../usePortfolioLabels';

export interface PositionsTableProps {
    workspaceId: string;
    marketKey: string;
    marks: ReferenceMark[];
}

const numeric = { fontVariantNumeric: 'tabular-nums' } as const;

const Signed = ({ copper }: { copper?: number }) => {
    const { text, price: formatPrice } = usePortfolioLabels();
    return (
        <Typography variant='body2' component='span' sx={{ ...numeric, color: copper == null || copper === 0 ? 'text.secondary' : copper > 0 ? 'success.main' : 'error.main' }}>
            {copper == null ? text.common.unknown : `${copper > 0 ? '+' : ''}${formatPrice(copper)}`}
        </Typography>
    );
};

/**
 * Positions built from manual trade entries. Realized profit is a fact from those entries; the unrealized mark is an estimate
 * against a reference price and is kept in separate columns and a separate total.
 */
export const PositionsTable = ({ workspaceId, marketKey, marks }: PositionsTableProps) => {
    const { text, format, price: formatPrice, quantity: formatQuantity } = usePortfolioLabels();
    const labels = text.positions;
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
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={rows.length === 0} emptyMessage={labels.empty}>
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                    <Paper variant='outlined' sx={{ p: 1.5, flex: '1 1 220px' }}>
                        <Typography variant='caption' color='text.secondary' component='div'>{labels.realizedTitle}</Typography>
                        <Typography variant='h6' component='div'><Signed copper={realizedTotal} /></Typography>
                        <Typography variant='caption' color='text.secondary'>{labels.realizedNote}</Typography>
                    </Paper>
                    <Paper variant='outlined' sx={{ p: 1.5, flex: '1 1 220px' }}>
                        <Typography variant='caption' color='text.secondary' component='div'>{labels.capitalTitle}</Typography>
                        <Typography variant='h6' component='div' sx={numeric}>{formatPrice(basisTotal)}</Typography>
                        <Typography variant='caption' color='text.secondary'>{labels.capitalNote}</Typography>
                    </Paper>
                    <Paper variant='outlined' sx={{ p: 1.5, flex: '1 1 220px' }}>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                            <Typography variant='caption' color='text.secondary'>{labels.unrealizedTitle}</Typography>
                            <Chip size='small' variant='outlined' label={labels.estimate} />
                            {anyFixture && <Chip size='small' color='warning' label={labels.fixturePrices} />}
                        </Box>
                        <Typography variant='h6' component='div'>{heldRows.length === 0 ? '—' : unmarked === heldRows.length ? text.common.unknown : <Signed copper={unrealizedKnown} />}</Typography>
                        <Typography variant='caption' color='text.secondary'>
                            {labels.unrealizedNote}
                            {unmarked > 0 && unmarked < heldRows.length ? format.fill(labels.excludes, { count: unmarked }) : ''}
                        </Typography>
                    </Paper>
                </Box>
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label={labels.tableLabel} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                <TableCell>{labels.headings.item}</TableCell>
                                <TableCell align='right'>{labels.headings.held}</TableCell>
                                <TableCell align='right'>{labels.headings.averageCost}</TableCell>
                                <TableCell align='right'>{labels.headings.costBasis}</TableCell>
                                <TableCell align='right'>{labels.headings.realized}</TableCell>
                                <TableCell align='right'>{labels.headings.reference}</TableCell>
                                <TableCell align='right'>{labels.headings.unrealized}</TableCell>
                                <TableCell>{labels.headings.referenceAge}</TableCell>
                                <TableCell align='right'>{labels.headings.boughtSold}</TableCell>
                                <TableCell align='right'>{labels.headings.fees}</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {rows.map(({ position, mark, held, unrealized }) => (
                                <TableRow key={position.id.toString()}>
                                    <TableCell component='th' scope='row'>{position.itemName} <Typography variant='caption' color='text.secondary'>#{position.itemId}</Typography></TableCell>
                                    <TableCell align='right' sx={numeric}>{formatQuantity(position.quantity)}</TableCell>
                                    <TableCell align='right' sx={numeric}>{held ? formatPrice(Math.round(position.costBasisCopper / position.quantity)) : '—'}</TableCell>
                                    <TableCell align='right' sx={numeric}>{held ? formatPrice(position.costBasisCopper) : '—'}</TableCell>
                                    <TableCell align='right'><Signed copper={position.realizedProfitCopper} /></TableCell>
                                    <TableCell align='right' sx={numeric}>{held ? <>{mark?.referenceCopper != null ? formatPrice(mark.referenceCopper) : text.common.unknown}<PriceHistoryLabel depth={mark?.historyDepth} /></> : '—'}</TableCell>
                                    <TableCell align='right'>{held ? <Signed copper={unrealized} /> : '—'}</TableCell>
                                    <TableCell>{held && mark?.referenceCopper != null ? <FreshnessChip observedAt={mark.observedAt} /> : '—'}</TableCell>
                                    <TableCell align='right' sx={numeric}>{format.fill(labels.boughtSoldValue, { bought: formatQuantity(position.boughtQuantity), sold: formatQuantity(position.soldQuantity) })}</TableCell>
                                    <TableCell align='right' sx={numeric}>{formatPrice(position.totalFeesCopper)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
                <Typography variant='caption' color='text.secondary'>{labels.method}                </Typography>
            </Box>
        </QueryState>
    );
};
