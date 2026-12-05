// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { ProviderCoverage } from './History';
import { FixtureChip } from '../../MarketChips';
import { usePricesLabels } from '../usePricesLabels';

/** What each source contributed to this item's series: span, counts, schema version and evidence type. */
export const ProviderCoverageTable = ({ coverage }: { coverage: ProviderCoverage[] }) => {
    const { text, dateTime: formatDateTime } = usePricesLabels();
    const headings = text.coverage.headings;
    return (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label={text.coverage.tableLabel} sx={scrollTableSx}>
            <TableHead>
                <TableRow>
                    {[headings.source, headings.evidence, headings.first, headings.latest, headings.snapshots, headings.withoutAsk, headings.lastRetrieved, headings.schema].map(h => <TableCell key={h}>{h}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {coverage.map(row => (
                    <TableRow key={row.providerId}>
                        <TableCell component='th' scope='row'>{row.providerId} {row.isFixture && <FixtureChip />}</TableCell>
                        <TableCell>{row.factType || text.coverage.unknown}</TableCell>
                        <TableCell>{formatDateTime(row.firstObservedAt)}</TableCell>
                        <TableCell>{formatDateTime(row.lastObservedAt)}</TableCell>
                        <TableCell align='right'>{row.snapshotCount}</TableCell>
                        <TableCell align='right'>{row.snapshotsWithoutAsk}</TableCell>
                        <TableCell>{formatDateTime(row.lastRetrievedAt)}</TableCell>
                        <TableCell>{row.schemaVersion || text.coverage.unknown}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>

    );
};
