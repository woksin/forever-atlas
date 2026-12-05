// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Paper, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { FixtureChip, FreshnessChip } from '../../MarketChips';
import { useMarketFormat } from '../../useMarketFormat';
import { MarketReferencesForItem } from './CrossMarket';
import { crossMarketText } from './crossMarketText';

export const CrossMarketPanel = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [result] = MarketReferencesForItem.use({ workspaceId, itemId });
    const text = useTranslation(crossMarketText);
    const { dateTime, format, price } = useMarketFormat();
    if (result.isSuccess && !result.isPerforming && result.data.length < 2) return null;
    const hints = result.data.flatMap(row => row.hints.map(hint => ({ from: row.marketKey, ...hint })));
    return <Stack component='section' spacing={1} aria-labelledby='cross-market-title'>
        <Typography variant='h6' component='h2' id='cross-market-title'>{text.title}</Typography>
        <QueryState {...result}>
            <Typography color='text.secondary' variant='body2'>{text.basis}</Typography>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.title} sx={scrollTableSx}>
                    <TableHead><TableRow>{[text.market, text.reference, text.freshness, text.source]
                        .map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{result.data.map(row => <TableRow key={row.marketKey}>
                        <TableCell component='th' scope='row'>{row.marketKey}</TableCell>
                        <TableCell>{price(row.referenceCopper)} <PriceHistoryLabel depth={row.historyDepth} /></TableCell>
                        <TableCell>
                            <FreshnessChip observedAt={row.observedAt} factType={row.factType} />
                            <Typography variant='caption' display='block'>{dateTime(row.observedAt)}</Typography>
                        </TableCell>
                        <TableCell>{row.providerId} {row.isFixture && <FixtureChip />}
                            <Typography variant='caption' display='block'>
                                {[row.canRedistribute ? text.exportAllowed : text.noExport, row.canDiscloseToAi ? text.aiAllowed : text.noAi].join(' · ')}
                            </Typography>
                            {!row.canRedistribute && !row.canDiscloseToAi && <Typography variant='caption'>{text.local}</Typography>}
                        </TableCell>
                    </TableRow>)}</TableBody>
                </Table>
            </TableContainer>
            {hints.length > 0 && <Stack spacing={0.5}>
                <Typography variant='subtitle1' component='h3'>{text.hintTitle}</Typography>
                {hints.map(hint => <Typography variant='body2' key={`${hint.from}:${hint.destination}`}>
                    {format.fill(text.hint, { from: hint.from, to: hint.destination, spread: price(hint.spreadAfterCutCopper),
                        cut: format.number(hint.cutBasisPoints / 100, 2), source: hint.feeSource })}{' '}
                    {hint.depositCopper == null ? text.depositUnknown : format.fill(text.deposit, { amount: price(hint.depositCopper) })}
                </Typography>)}
                <Typography variant='body2' color='text.secondary'>{text.caution}</Typography>
            </Stack>}
        </QueryState>
    </Stack>;
};
