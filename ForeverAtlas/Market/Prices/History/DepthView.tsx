// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { DepthStep } from './History';
import { FreshnessChip } from '../../MarketChips';
import { usePricesLabels } from '../usePricesLabels';

export interface DepthViewProps {
    depth?: DepthStep[];
    observedAt?: Date;
}

/** The ask book at its own observation time: what each further unit costs, cheapest first. */
export const DepthView = ({ depth, observedAt }: DepthViewProps) => {
    const { text, format, price: formatPrice, quantity: formatQuantity } = usePricesLabels();
    if (!depth) {
        return <Typography color='text.secondary'>{text.depth.unknown}</Typography>;
    }
    if (depth.length === 0) {
        return (
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                <Typography color='text.secondary'>{text.depth.nothingListed}</Typography>
                <FreshnessChip observedAt={observedAt} />
            </Box>
        );
    }
    const total = depth[depth.length - 1].cumulativeQuantity;

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                <Typography variant='body2' color='text.secondary'>{format.fill(text.depth.book, { units: formatQuantity(total), levels: depth.length })}</Typography>
                <FreshnessChip observedAt={observedAt} />
            </Box>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.depth.tableLabel} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            <TableCell align='right'>{text.depth.unitPrice}</TableCell>
                            <TableCell align='right'>{text.depth.units}</TableCell>
                            <TableCell align='right'>{text.depth.listings}</TableCell>
                            <TableCell align='right'>{text.depth.cumulativeUnits}</TableCell>
                            <TableCell align='right'>{text.depth.costToBuy}</TableCell>
                            <TableCell align='right'>{text.depth.averageUnitCost}</TableCell>
                            <TableCell sx={{ width: '22%' }}>{text.depth.share}</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {depth.map(step => (
                            <TableRow key={step.unitPriceCopper}>
                                <TableCell component='th' scope='row' align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatPrice(step.unitPriceCopper)}</TableCell>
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
            <Typography variant='caption' color='text.secondary'>{text.depth.note}            </Typography>
        </Box>
    );
};
