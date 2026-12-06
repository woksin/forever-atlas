// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Fragment, ReactNode, useState } from 'react';
import { Box, Button, Chip, Collapse, Link as MuiLink, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { scrollTableSx } from '../../../Design/responsive';
import { formatCopper, formatRelative } from '../../../Design/format';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { StockDetails, StockSummary } from '../../../Inventory/Stock/Claims/StockEvidence';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { dealLabel, dealText } from '../dealText';
import { MarketDeal } from './Finding';

/** A scan is evidence at a point in time, never a current or confirmed listing. */
const ScanTime = ({ observedAt, factType }: { observedAt?: Date | string | null; factType: string }) => {
    const { table } = useTranslation(dealText);
    const format = useMessageFormat();
    if (!observedAt) return <>{table.unknownTime}</>;
    const time = format.instant(observedAt);
    return <>{factType === 'inferred'
        ? format.fill(table.observedNoLaterThan, { time })
        : format.fill(table.observed, { time, age: formatRelative(observedAt, new Date(), format.locale) })}</>;
};

const Evidence = ({ deal }: { deal: MarketDeal }) => {
    const { table, confidence } = useTranslation(dealText);
    const format = useMessageFormat();
    const evidence = deal.evidence;
    return <Box sx={{ display: 'grid', gap: 0.5 }}>
        <Typography variant='body2'><ScanTime observedAt={evidence.observedAt} factType={evidence.factType} /></Typography>
        <Box sx={{ display: 'flex', gap: 0.75, flexWrap: 'wrap', alignItems: 'center' }}>
            {evidence.isStale && <Chip size='small' color='error' label={table.stale} />}
            {evidence.isFixture && <Chip size='small' color='warning' label={table.fixture} />}
            <Chip size='small' variant='outlined' label={format.fill(table.source, { source: evidence.source })} />
            <PriceHistoryLabel depth={evidence.historyDepth} />
            {deal.kind !== 'below-vendor' && <Chip size='small' variant='outlined'
                label={format.fill(table.confidence, { level: dealLabel(confidence, evidence.confidence) })} />}
        </Box>
    </Box>;
};

const Reagents = ({ craft }: { craft: NonNullable<MarketDeal['craft']> }) => {
    const { table } = useTranslation(dealText);
    const format = useMessageFormat();
    return <Box>
        <Typography variant='body2'>
            {format.fill(table.craftOutput, {
                recipe: craft.recipeName, profession: craft.professionKey, count: craft.outputQuantity,
                price: formatCopper(craft.typicalUnitCopper, format.locale),
            })}
            {craft.knownBy.length > 0 && <> {format.fill(table.knownBy, { characters: craft.knownBy.join(', ') })}</>}
        </Typography>
        <Table size='small' aria-label={format.fill(table.reagents, { recipe: craft.recipeName })} sx={[scrollTableSx, { maxWidth: 720 }]}>
            <TableHead>
                <TableRow>
                    <TableCell>{table.reagent}</TableCell><TableCell align='right'>{table.quantity}</TableCell>
                    <TableCell align='right'>{table.reagentAsk}</TableCell><TableCell>{table.reagentScan}</TableCell>
                </TableRow>
            </TableHead>
            <TableBody>
                {craft.reagents.map(reagent => (
                    <TableRow key={reagent.itemId}>
                        <TableCell component='th' scope='row'>{reagent.itemName}</TableCell>
                        <TableCell align='right'>{format.number(reagent.quantity)}</TableCell>
                        <TableCell align='right'>{formatCopper(reagent.unitCopper, format.locale)}</TableCell>
                        <TableCell>
                            <ScanTime observedAt={reagent.observedAt} factType={reagent.factType} />
                            {' · '}{format.fill(table.source, { source: reagent.source })}
                            {reagent.isStale && <> · {table.stale}</>}{reagent.isFixture && <> · {table.fixture}</>}
                        </TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </Box>;
};

const Details = ({ deal }: { deal: MarketDeal }) => {
    const { table, assumptions } = useTranslation(dealText);
    const format = useMessageFormat();
    const assumptionText = (assumption: MarketDeal['assumptions'][number]) => {
        const template = dealLabel(assumptions, assumption.code);
        if (template === assumption.code) return assumption.text;
        switch (assumption.code) {
            case 'cut-applied':
                return assumption.amount == null ? assumption.text
                    : format.fill(template, { percent: format.number(assumption.amount), source: assumption.source ?? '' });
            case 'deposit-deducted':
                return assumption.amount == null ? assumption.text
                    : format.fill(template, { deposit: formatCopper(assumption.amount, format.locale) });
            default:
                return template;
        }
    };
    return <Box sx={{ display: 'grid', gap: 1, py: 1 }}>
        {deal.kind === 'below-vendor' && (
            <Typography variant='body2'>{deal.vendorObservedAt
                ? format.fill(table.vendorObserved, { time: format.instant(deal.vendorObservedAt) }) : table.vendorTimeUnknown}</Typography>
        )}
        {deal.kind === 'below-typical' && deal.percentOfTypical != null && (
            <Typography variant='body2'>{format.fill(table.typical, {
                percent: format.number(deal.percentOfTypical, 1), price: formatCopper(deal.compareCopper, format.locale),
            })}</Typography>
        )}
        {deal.evidence.unitsListed != null && (
            <Typography variant='body2'>{format.fill(table.units, { count: deal.evidence.unitsListed })}</Typography>
        )}
        {deal.craft && <Reagents craft={deal.craft} />}
        <Box>
            <Typography variant='body2' sx={{ fontWeight: 600 }}>{table.assumptions}</Typography>
            <Box component='ul' sx={{ m: 0, pl: 2.5 }}>
                {deal.assumptions.map(assumption => <Typography key={assumption.code} component='li' variant='body2'>{assumptionText(assumption)}</Typography>)}
            </Box>
        </Box>
    </Box>;
};

const DealStock = ({ workspaceId, deal }: { workspaceId: Guid; deal: MarketDeal }) => deal.stock ? <>
    <StockSummary position={deal.stock} />
    <StockDetails workspaceId={workspaceId} itemId={deal.itemId} itemName={deal.itemName} />
</> : null;

export interface DealsTableProps {
    workspaceId: Guid;
    deals: MarketDeal[];
    renderActions?: (deal: MarketDeal) => ReactNode;
}

/** One row per observed price gap, with the scan it rests on beside it and the assumptions one click away. */
export const DealsTable = ({ workspaceId, deals, renderActions }: DealsTableProps) => {
    const { table, kinds, comparisons, assumptions } = useTranslation(dealText);
    const format = useMessageFormat();
    const [open, setOpen] = useState<string>();
    return (
        <TableContainer component={Paper} variant='outlined'>
            <Table size='small' aria-label={table.name} sx={scrollTableSx}>
                <TableHead>
                    <TableRow>
                        <TableCell>{table.item}</TableCell>
                        <TableCell>{table.kind}</TableCell>
                        <TableCell align='right'>{table.cost}</TableCell>
                        <TableCell align='right'>{table.comparison}</TableCell>
                        <TableCell align='right'>{table.gap}</TableCell>
                        <TableCell>{table.evidence}</TableCell>
                        <TableCell />
                    </TableRow>
                </TableHead>
                <TableBody>
                    {deals.map(deal => {
                        const key = `${deal.kind}:${deal.itemId}:${deal.craft?.recipeId ?? ''}`;
                        const isOpen = open === key;
                        return (
                            <Fragment key={key}>
                                <TableRow>
                                    <TableCell component='th' scope='row'>
                                        <MuiLink component={Link} to={`/market/items/${deal.itemId}`}>{deal.itemName}</MuiLink>
                                        {deal.craft && <Typography variant='body2' color='text.secondary'>{format.fill(table.craft, { recipe: deal.craft.recipeName })}</Typography>}
                                        <DealStock workspaceId={workspaceId} deal={deal} />
                                    </TableCell>
                                    <TableCell>{dealLabel(kinds, deal.kind)}</TableCell>
                                    <TableCell align='right'>
                                        {formatCopper(deal.costCopper, format.locale)}
                                        <Typography variant='body2' color='text.secondary'>{deal.craft ? table.craftCost : table.askCost}</Typography>
                                    </TableCell>
                                    <TableCell align='right'>
                                        {formatCopper(deal.compareCopper, format.locale)}
                                        <Typography variant='body2' color='text.secondary'>{deal.craft && deal.assumptions.some(assumption => assumption.code === 'deposit-unknown')
                                            ? assumptions['deposit-unknown'] : dealLabel(comparisons, deal.kind)}</Typography>
                                    </TableCell>
                                    <TableCell align='right'>
                                        {formatCopper(deal.profitCopper, format.locale)}
                                        <Typography variant='body2' color='text.secondary'>{deal.craft ? table.craftGap : table.unitGap}</Typography>
                                        {deal.craft && <Typography variant='caption' display='block'>{assumptions['fee-scenario']}</Typography>}
                                    </TableCell>
                                    <TableCell><Evidence deal={deal} /></TableCell>
                                    <TableCell>
                                        <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap', justifyContent: 'flex-end' }}>
                                            <Button size='small' color='inherit' aria-expanded={isOpen} onClick={() => setOpen(isOpen ? undefined : key)}
                                                aria-label={format.fill(isOpen ? table.hideDetailsFor : table.showDetailsFor, { item: deal.itemName })}>
                                                {isOpen ? table.hideDetails : table.details}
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
