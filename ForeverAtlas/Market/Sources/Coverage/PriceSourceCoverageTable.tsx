// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { FixtureChip } from '../../MarketChips';
import { formatDateTime } from '../../marketFormat';
import { PriceSourceCoverageForScope } from './Coverage';

export const PriceSourceCoverageTable = ({ marketKey, workspaceId }: { marketKey?: string; workspaceId?: Guid }) => {
    const [result] = PriceSourceCoverageForScope.use({ marketKey, workspaceId });
    return <>
        <Typography variant='body2' color='text.secondary' sx={{ mb: 1 }}>
            {marketKey ? `Observed items in ${marketKey}.` : 'Select a market to see auction coverage.'} Vendor floors belong to the selected workspace, not the market.
        </Typography>
        <QueryState {...result}>
            {result.hasData && <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Price source coverage'>
                    <TableHead><TableRow>{['Source', 'Items', 'Oldest observation', 'Newest observation']
                        .map(heading => <TableCell key={heading}>{heading}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{result.data.map(row => <TableRow key={`${row.source}:${row.isFixture}`}>
                        <TableCell>{row.name} {row.isFixture && <FixtureChip />}</TableCell>
                        <TableCell>{row.itemCount.toLocaleString()}</TableCell>
                        <TableCell>{formatDateTime(row.oldestObservedAt)}</TableCell>
                        <TableCell>{formatDateTime(row.newestObservedAt)}</TableCell>
                    </TableRow>)}</TableBody>
                </Table>
            </TableContainer>}
        </QueryState>
    </>;
};
