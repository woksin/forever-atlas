// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { QueryState } from '../../../Design/QueryState';
import { formatCopper, formatRelative } from '../../../Design/format';
import { FixtureChip } from '../../MarketChips';
import { usePricesLabels } from '../usePricesLabels';
import { PriceSourceQuote, SourcesForItem } from './SourceComparison';

const disagreementPercent = 20;

const spreadOf = (quotes: PriceSourceQuote[]) => {
    const minima = quotes.filter(quote => quote.isMarketMinimum && (quote.unitCopper ?? 0) > 0).map(quote => quote.unitCopper!);
    if (minima.length < 2) return undefined;
    const min = Math.min(...minima);
    return 100 * (Math.max(...minima) - min) / min;
};


export const SourceComparisonPanel = ({ marketKey, itemId, workspaceId }: { marketKey: string; itemId: number; workspaceId?: Guid }) => {
    const { text, format, dateTime: formatDateTime } = usePricesLabels();
    const unitPrice = (copper?: number) => {
        if (copper == null) return text.comparison.unknown;
        const whole = Math.round(copper);
        return `${whole === copper ? '' : '≈ '}${formatCopper(whole, format.locale)}`;
    };
    const relativeAge = (seconds: number | undefined) => {
        if (seconds == null) return text.comparison.unknown;
        const now = new Date();
        return formatRelative(new Date(now.getTime() - seconds * 1000), now, format.locale);
    };
    const [result] = SourcesForItem.use({ marketKey, itemId, workspaceId });
    const quotes = result.data;
    const spread = spreadOf(quotes);
    return <Box component='section' aria-labelledby='source-comparison-title' sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h6' component='h2' id='source-comparison-title'>{text.comparison.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.comparison.explanation}</Typography>
        <QueryState {...result} isEmpty={result.hasData && quotes.length === 0} emptyMessage={text.comparison.empty}>
            {spread !== undefined && spread > disagreementPercent && <Alert severity='warning'>{format.fill(text.comparison.disagreement, { percent: format.number(spread, 1) })}            </Alert>}
            {quotes.length > 0 && <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.comparison.tableLabel} sx={scrollTableSx}>
                    <TableHead><TableRow>{[text.comparison.headings.source, text.comparison.headings.basis, text.comparison.headings.price, text.comparison.headings.observed,
                        text.comparison.headings.age, text.comparison.headings.confidence, text.comparison.headings.provenance]
                        .map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{quotes.map(quote => <TableRow key={`${quote.source}:${quote.isFixture}:${quote.basis}`}>
                        <TableCell component='th' scope='row'>{quote.source} {quote.isFixture && <FixtureChip />}</TableCell>
                        <TableCell>{quote.basis}</TableCell>
                        <TableCell>{!quote.historyDepth?.isWarmingUp && unitPrice(quote.unitCopper)}<PriceHistoryLabel depth={quote.historyDepth} /></TableCell>
                        <TableCell>{formatDateTime(quote.observedAt)}</TableCell>
                        <TableCell>{relativeAge(quote.ageSeconds)}</TableCell>
                        <TableCell>{quote.confidence}</TableCell>
                        <TableCell>{[quote.factType, quote.providerMarketKey, quote.schemaVersion].filter(Boolean).join(' · ')}
                            {quote.retrievedAt && <Typography variant='caption' display='block'>{format.fill(text.comparison.retrieved, { time: formatDateTime(quote.retrievedAt) })}</Typography>}
                        </TableCell>
                    </TableRow>)}</TableBody>
                </Table>
            </TableContainer>}
        </QueryState>
    </Box>;
};
