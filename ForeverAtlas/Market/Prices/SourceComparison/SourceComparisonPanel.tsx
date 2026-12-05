// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { formatCopper, formatRelative } from '../../../Design/format';
import { FixtureChip } from '../../MarketChips';
import { formatDateTime } from '../../marketFormat';
import { PriceSourceQuote, SourcesForItem } from './SourceComparison';

const disagreementPercent = 20;

const spreadOf = (quotes: PriceSourceQuote[]) => {
    const minima = quotes.filter(quote => quote.isMarketMinimum && (quote.unitCopper ?? 0) > 0).map(quote => quote.unitCopper!);
    if (minima.length < 2) return undefined;
    const min = Math.min(...minima);
    return 100 * (Math.max(...minima) - min) / min;
};

const unitPrice = (copper?: number) => {
    if (copper == null) return 'Unknown';
    const whole = Math.round(copper);
    return `${whole === copper ? '' : '≈ '}${formatCopper(whole)}`;
};

const relativeAge = (seconds: number | undefined) => {
    if (seconds == null) return 'Unknown';
    const now = new Date();
    return formatRelative(new Date(now.getTime() - seconds * 1000), now);
};

export const SourceComparisonPanel = ({ marketKey, itemId, workspaceId }: { marketKey: string; itemId: number; workspaceId?: Guid }) => {
    const [result] = SourcesForItem.use({ marketKey, itemId, workspaceId });
    const quotes = result.data;
    const spread = spreadOf(quotes);
    return <Box component='section' aria-labelledby='source-comparison-title' sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h6' component='h2' id='source-comparison-title'>Compare price sources</Typography>
        <Typography variant='body2' color='text.secondary'>Latest retained evidence per source, not live listings or sales. Spread compares real, dated minimum asks only.</Typography>
        <QueryState {...result} isEmpty={result.hasData && quotes.length === 0} emptyMessage='No source observations for this item and market.'>
            {spread !== undefined && spread > disagreementPercent && <Alert severity='warning'>
                Minimum asks differ by {spread.toFixed(1)}% relative to the lowest ask. Check observation times before comparing.
            </Alert>}
            {quotes.length > 0 && <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Price source comparison'>
                    <TableHead><TableRow>{['Source', 'Basis', 'Price per unit', 'Observed', 'Age', 'Confidence', 'Provenance']
                        .map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{quotes.map(quote => <TableRow key={`${quote.source}:${quote.isFixture}:${quote.basis}`}>
                        <TableCell>{quote.source} {quote.isFixture && <FixtureChip />}</TableCell>
                        <TableCell>{quote.basis}</TableCell>
                        <TableCell>{unitPrice(quote.unitCopper)}</TableCell>
                        <TableCell>{formatDateTime(quote.observedAt)}</TableCell>
                        <TableCell>{relativeAge(quote.ageSeconds)}</TableCell>
                        <TableCell>{quote.confidence}</TableCell>
                        <TableCell>{[quote.factType, quote.providerMarketKey, quote.schemaVersion].filter(Boolean).join(' · ')}
                            {quote.retrievedAt && <Typography variant='caption' display='block'>Retrieved {formatDateTime(quote.retrievedAt)}</Typography>}
                        </TableCell>
                    </TableRow>)}</TableBody>
                </Table>
            </TableContainer>}
        </QueryState>
    </Box>;
};
