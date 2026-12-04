// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from '@mui/material';
import { ProviderCoverage } from './History';
import { FixtureChip } from '../../MarketChips';
import { formatDateTime } from '../../marketFormat';

/** What each source contributed to this item's series: span, counts, schema version and evidence type. */
export const ProviderCoverageTable = ({ coverage }: { coverage: ProviderCoverage[] }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Provider coverage'>
            <TableHead>
                <TableRow>
                    {['Source', 'Evidence', 'First observation', 'Latest observation', 'Snapshots', 'Without ask', 'Last retrieved', 'Schema'].map(h => <TableCell key={h}>{h}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {coverage.map(row => (
                    <TableRow key={row.providerId}>
                        <TableCell>{row.providerId} {row.isFixture && <FixtureChip />}</TableCell>
                        <TableCell>{row.factType || 'Unknown'}</TableCell>
                        <TableCell>{formatDateTime(row.firstObservedAt)}</TableCell>
                        <TableCell>{formatDateTime(row.lastObservedAt)}</TableCell>
                        <TableCell align='right'>{row.snapshotCount}</TableCell>
                        <TableCell align='right'>{row.snapshotsWithoutAsk}</TableCell>
                        <TableCell>{formatDateTime(row.lastRetrievedAt)}</TableCell>
                        <TableCell>{row.schemaVersion || 'Unknown'}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);
