// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fragment, ReactNode, useState } from 'react';
import { Box, Button, Chip, Collapse, Link as MuiLink, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { ConfidenceChip, FixtureChip } from '../../MarketChips';
import { formatDateTime, formatPrice, formatQuantity } from '../../marketFormat';
import { formatRelative } from '../../../Design/format';
import { compareLabels, kindLabel } from '../dealText';
import { MarketDeal } from './Finding';

const inferredFactType = 'inferred';

/** The scan a deal rests on, in the words the finder is allowed to use: observed, at a time, never current or certain. */
const observedText = (deal: MarketDeal): string => {
    const at = formatDateTime(deal.evidence.observedAt);
    return deal.evidence.factType === inferredFactType
        ? `Observed in your scans no later than ${at} (file time; the scan may be older)`
        : `Observed in your scans at ${at} (${formatRelative(deal.evidence.observedAt)})`;
};

const Evidence = ({ deal }: { deal: MarketDeal }) => (
    <Box sx={{ display: 'grid', gap: 0.5 }}>
        <Typography variant='body2'>{observedText(deal)}</Typography>
        <Box sx={{ display: 'flex', gap: 0.75, flexWrap: 'wrap', alignItems: 'center' }}>
            {deal.evidence.isStale && <Chip size='small' color='error' label='Stale scan' />}
            {deal.evidence.isFixture && <FixtureChip />}
            <Chip size='small' variant='outlined' label={`Source: ${deal.evidence.source}`} />
            <Chip size='small' variant='outlined' label={`Earlier priced scans: ${deal.evidence.sampleCount}`} />
            <ConfidenceChip confidence={deal.evidence.confidence} />
        </Box>
    </Box>
);

const Details = ({ deal }: { deal: MarketDeal }) => (
    <Box sx={{ display: 'grid', gap: 1, py: 1 }}>
        {deal.kind === 'below-vendor' && (
            <Typography variant='body2'>Vendor sell price observed in your item catalog {deal.vendorObservedAt ? `at ${formatDateTime(deal.vendorObservedAt)}` : 'at an unknown time'}.</Typography>
        )}
        {deal.kind === 'below-typical' && deal.percentOfTypical != null && (
            <Typography variant='body2'>The ask was {deal.percentOfTypical.toFixed(1)}% of the typical price of {formatPrice(deal.compareCopper)}.</Typography>
        )}
        {deal.evidence.unitsListed != null && (
            <Typography variant='body2'>Units listed in that scan, at any price: {formatQuantity(deal.evidence.unitsListed)}.</Typography>
        )}
        {deal.craft && (
            <Box>
                <Typography variant='body2'>
                    {deal.craft.recipeName} ({deal.craft.professionKey}) makes {deal.craft.outputQuantity} at a typical {formatPrice(deal.craft.typicalUnitCopper)} each.
                    Recorded as known by {deal.craft.knownBy.join(', ') || 'no character'}.
                </Typography>
                <Table size='small' aria-label={`Reagents of ${deal.craft.recipeName}`} sx={{ maxWidth: 720 }}>
                    <TableHead>
                        <TableRow>
                            <TableCell>Reagent to buy</TableCell><TableCell align='right'>Quantity</TableCell>
                            <TableCell align='right'>Cheapest ask each</TableCell><TableCell>Observed in your scans</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {deal.craft.reagents.map(reagent => (
                            <TableRow key={reagent.itemId}>
                                <TableCell>{reagent.itemName}</TableCell>
                                <TableCell align='right'>{reagent.quantity}</TableCell>
                                <TableCell align='right'>{formatPrice(reagent.unitCopper)}</TableCell>
                                <TableCell>
                                    {reagent.observedAt ? `${formatDateTime(reagent.observedAt)} · ${reagent.source}` : reagent.source}
                                    {reagent.isStale && ' · stale'}{reagent.isFixture && ' · synthetic fixture'}
                                </TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </Box>
        )}
        <Box>
            <Typography variant='body2' sx={{ fontWeight: 600 }}>Assumptions</Typography>
            <Box component='ul' sx={{ m: 0, pl: 2.5 }}>
                {deal.assumptions.map(assumption => <Typography key={assumption} component='li' variant='body2'>{assumption}</Typography>)}
            </Box>
        </Box>
    </Box>
);

export interface DealsTableProps {
    deals: MarketDeal[];
    renderActions?: (deal: MarketDeal) => ReactNode;
}

/** One row per observed price gap, with the scan it rests on beside it and the assumptions one click away. */
export const DealsTable = ({ deals, renderActions }: DealsTableProps) => {
    const [open, setOpen] = useState<string>();
    return (
        <TableContainer component={Paper} variant='outlined'>
            <Table size='small' aria-label='Deals observed in your scans'>
                <TableHead>
                    <TableRow>
                        <TableCell>Item</TableCell>
                        <TableCell>Kind</TableCell>
                        <TableCell align='right'>Cost</TableCell>
                        <TableCell align='right'>Compared with</TableCell>
                        <TableCell align='right'>Gap</TableCell>
                        <TableCell>Evidence</TableCell>
                        <TableCell />
                    </TableRow>
                </TableHead>
                <TableBody>
                    {deals.map(deal => {
                        const key = `${deal.kind}:${deal.itemId}`;
                        const isOpen = open === key;
                        return (
                            <Fragment key={key}>
                                <TableRow>
                                    <TableCell>
                                        <MuiLink component={Link} to={`/market/items/${deal.itemId}`}>{deal.itemName}</MuiLink>
                                        {deal.craft && <Typography variant='body2' color='text.secondary'>Craft: {deal.craft.recipeName}</Typography>}
                                    </TableCell>
                                    <TableCell>{kindLabel(deal.kind)}</TableCell>
                                    <TableCell align='right'>
                                        {formatPrice(deal.costCopper)}
                                        <Typography variant='body2' color='text.secondary'>{deal.craft ? 'reagents, one craft' : 'cheapest ask, each'}</Typography>
                                    </TableCell>
                                    <TableCell align='right'>
                                        {formatPrice(deal.compareCopper)}
                                        <Typography variant='body2' color='text.secondary'>{compareLabels[deal.kind] ?? ''}</Typography>
                                    </TableCell>
                                    <TableCell align='right'>
                                        {formatPrice(deal.profitCopper)}
                                        <Typography variant='body2' color='text.secondary'>{deal.craft ? 'per craft, not guaranteed' : 'each, not guaranteed'}</Typography>
                                    </TableCell>
                                    <TableCell><Evidence deal={deal} /></TableCell>
                                    <TableCell>
                                        <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap', justifyContent: 'flex-end' }}>
                                            <Button size='small' color='inherit' aria-expanded={isOpen} onClick={() => setOpen(isOpen ? undefined : key)}
                                                aria-label={`${isOpen ? 'Hide' : 'Show'} assumptions for ${deal.itemName}`}>
                                                {isOpen ? 'Hide details' : 'Details'}
                                            </Button>
                                            {renderActions?.(deal)}
                                        </Box>
                                    </TableCell>
                                </TableRow>
                                <TableRow>
                                    <TableCell colSpan={7} sx={{ py: 0, borderBottom: isOpen ? undefined : 'none' }}>
                                        <Collapse in={isOpen} unmountOnExit><Details deal={deal} /></Collapse>
                                    </TableCell>
                                </TableRow>
                            </Fragment>
                        );
                    })}
                </TableBody>
            </Table>
        </TableContainer>
    );
};
