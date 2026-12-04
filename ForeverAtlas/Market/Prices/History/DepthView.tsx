// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { DepthStep } from './History';
import { FreshnessChip } from '../../MarketChips';
import { formatPrice, formatQuantity } from '../../marketFormat';

export interface DepthViewProps {
    depth?: DepthStep[];
    observedAt?: Date;
}

/** The ask book at its own observation time: what each further unit costs, cheapest first. */
export const DepthView = ({ depth, observedAt }: DepthViewProps) => {
    if (!depth) {
        return <Typography color='text.secondary'>Depth is unknown: no source reported the order book for this item.</Typography>;
    }
    if (depth.length === 0) {
        return (
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                <Typography color='text.secondary'>Nothing was listed when the book was last observed.</Typography>
                <FreshnessChip observedAt={observedAt} />
            </Box>
        );
    }
    const total = depth[depth.length - 1].cumulativeQuantity;

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                <Typography variant='body2' color='text.secondary'>Book of {formatQuantity(total)} units in {depth.length} price levels.</Typography>
                <FreshnessChip observedAt={observedAt} />
            </Box>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Ask depth'>
                    <TableHead>
                        <TableRow>
                            <TableCell align='right'>Unit price</TableCell>
                            <TableCell align='right'>Units</TableCell>
                            <TableCell align='right'>Listings</TableCell>
                            <TableCell align='right'>Cumulative units</TableCell>
                            <TableCell align='right'>Cost to buy this far</TableCell>
                            <TableCell align='right'>Average unit cost</TableCell>
                            <TableCell sx={{ width: '22%' }}>Share of book</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {depth.map(step => (
                            <TableRow key={step.unitPriceCopper}>
                                <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatPrice(step.unitPriceCopper)}</TableCell>
                                <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatQuantity(step.quantity)}</TableCell>
                                <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatQuantity(step.listings)}</TableCell>
                                <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatQuantity(step.cumulativeQuantity)}</TableCell>
                                <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatPrice(step.cumulativeCostCopper)}</TableCell>
                                <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatPrice(Math.ceil(step.cumulativeCostCopper / step.cumulativeQuantity))}</TableCell>
                                <TableCell>
                                    <Box aria-hidden sx={{ height: 8, borderRadius: 1, bgcolor: 'action.hover' }}>
                                        <Box sx={{ height: 8, borderRadius: 1, bgcolor: 'primary.main', width: `${Math.max(2, (step.cumulativeQuantity / total) * 100)}%` }} />
                                    </Box>
                                </TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
            <Typography variant='caption' color='text.secondary'>
                Costs are sums of listed asks, before any auction-house cut or deposit. Listings can be bought out or cancelled at any time after the observation.
            </Typography>
        </Box>
    );
};
