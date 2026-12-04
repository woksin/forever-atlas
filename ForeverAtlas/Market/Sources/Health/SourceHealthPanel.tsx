// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { AllSourceHealth, SourceHealth } from './Health';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { FixtureChip, FreshnessChip } from '../../MarketChips';

const failureLabel: Record<string, string> = {
    'disabled': 'Disabled',
    'not-supported': 'Not supported',
    'unavailable': 'Unreachable',
    'rate-limited': 'Rate limited',
    'unauthorized': 'Refused',
    'schema-changed': 'Schema changed',
    'no-data': 'No data',
};

const StatusChip = ({ source }: { source: SourceHealth }) => {
    if (source.consecutiveFailures > 0) {
        return <Chip size='small' color='error' label={`Failing · ${failureLabel[source.lastFailureClass ?? ''] ?? 'Error'}`} />;
    }
    return source.lastSuccessAt
        ? <Chip size='small' color='success' variant='outlined' label='Last refresh OK' />
        : <Chip size='small' variant='outlined' label='Never succeeded' />;
};

const marketLabel = (source: SourceHealth): string =>
    source.marketKey ? ([source.region, source.ruleset, source.house].filter(Boolean).join(' · ') || source.marketKey) : 'Before market discovery';

/** Health and freshness of every source feed, per market: last success, last data, what it delivered and why it last failed. */
export const SourceHealthPanel = () => {
    const [result] = AllSourceHealth.use();
    const rows = [...result.data].sort((a, b) => `${a.providerId}${a.marketKey}`.localeCompare(`${b.providerId}${b.marketKey}`));

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={rows.length === 0} emptyMessage='No source has been refreshed yet.'>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Source health'>
                    <TableHead>
                        <TableRow>
                            {['Source', 'Market', 'Status', 'Latest data', 'Last refresh', 'Items', 'Without ask', 'Rejected rows', 'Last failure'].map(h => <TableCell key={h}>{h}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {rows.map(source => (
                            <TableRow key={source.id.toString()}>
                                <TableCell>{source.providerId} {source.isFixture && <FixtureChip />}</TableCell>
                                <TableCell>{marketLabel(source)}</TableCell>
                                <TableCell><StatusChip source={source} /></TableCell>
                                <TableCell><FreshnessChip observedAt={source.lastDataAt} /></TableCell>
                                <TableCell>{formatRelative(source.lastSuccessAt)}</TableCell>
                                <TableCell align='right'>{source.itemCount ?? '—'}</TableCell>
                                <TableCell align='right'>{source.itemsWithoutAsk ?? '—'}</TableCell>
                                <TableCell align='right'>{source.rejectedRows ?? '—'}</TableCell>
                                <TableCell>
                                    {source.lastFailureAt
                                        ? <Typography variant='body2'>{failureLabel[source.lastFailureClass ?? ''] ?? 'Error'} · {formatRelative(source.lastFailureAt)}</Typography>
                                        : '—'}
                                </TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
        </QueryState>
    );
};
