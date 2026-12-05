// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { QueryState } from '../../../Design/QueryState';
import { FixtureChip } from '../../MarketChips';
import { useSourcesLabels } from '../useSourcesLabels';
import { PriceSourceCoverageForScope } from './Coverage';

export const PriceSourceCoverageTable = ({ marketKey, workspaceId }: { marketKey?: string; workspaceId?: Guid }) => {
    const { text: sources, format, dateTime: formatDateTime } = useSourcesLabels();
    const text = sources.coverage;
    const [result] = PriceSourceCoverageForScope.use({ marketKey, workspaceId });
    return <>
        <Typography variant='body2' color='text.secondary' sx={{ mb: 1 }}>
            {marketKey ? format.fill(text.observedIn, { market: marketKey }) : text.selectMarket}{text.vendorNote}
        </Typography>
        <QueryState {...result}>
            {result.hasData && <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.tableLabel} sx={scrollTableSx}>
                    <TableHead><TableRow>{[text.source, text.items, text.oldest, text.newest]
                        .map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{result.data.map(row => <TableRow key={`${row.source}:${row.isFixture}`}>
                        <TableCell component='th' scope='row'>{row.name} {row.isFixture && <FixtureChip />}</TableCell>
                        <TableCell>{row.itemCount.toLocaleString(format.locale)}</TableCell>
                        <TableCell>{formatDateTime(row.oldestObservedAt)}</TableCell>
                        <TableCell>{formatDateTime(row.newestObservedAt)}</TableCell>
                    </TableRow>)}</TableBody>
                </Table>
            </TableContainer>}
        </QueryState>
    </>;
};
