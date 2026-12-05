// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { AllSourceHealth, SourceHealth } from './Health';
import { QueryState } from '../../../Design/QueryState';
import { FixtureChip, FreshnessChip } from '../../MarketChips';
import { useSourcesLabels } from '../useSourcesLabels';
import { useStateIcon } from '../../../Design/StateIcon';

const failureKeys: Record<string, 'disabled' | 'notSupported' | 'unavailable' | 'rateLimited' | 'unauthorized' | 'schemaChanged' | 'noData'> = {
    'disabled': 'disabled',
    'not-supported': 'notSupported',
    'unavailable': 'unavailable',
    'rate-limited': 'rateLimited',
    'unauthorized': 'unauthorized',
    'schema-changed': 'schemaChanged',
    'no-data': 'noData',
};

const StatusChip = ({ source }: { source: SourceHealth }) => {
    const { text, format } = useSourcesLabels();
    const failed = source.consecutiveFailures > 0;
    const icon = useStateIcon(failed ? 'bad' : source.lastSuccessAt ? 'good' : 'neutral');
    const failure = (failureClass?: string) => text.health.failure[failureKeys[failureClass ?? ''] ?? 'error'];
    if (source.consecutiveFailures > 0) {
        return <Chip size='small' icon={icon} color='error' label={format.fill(text.health.failing, { reason: failure(source.lastFailureClass) })} />;
    }
    return source.lastSuccessAt
        ? <Chip size='small' icon={icon} color='success' variant='outlined' label={text.health.lastOk} />
        : <Chip size='small' icon={icon} variant='outlined' label={text.health.neverSucceeded} />;
};

/** Health and freshness of every source feed, per market: last success, last data, what it delivered and why it last failed. */
export const SourceHealthPanel = () => {
    const { text, format, relative } = useSourcesLabels();
    const failureLabel = (failureClass?: string) => text.health.failure[failureKeys[failureClass ?? ''] ?? 'error'];
    const marketLabel = (source: SourceHealth): string =>
        source.marketKey ? ([source.region, source.ruleset, source.house].filter(Boolean).join(' · ') || source.marketKey) : text.health.beforeDiscovery;
    const [result] = AllSourceHealth.use();
    const rows = [...result.data].sort((a, b) => `${a.providerId}${a.marketKey}`.localeCompare(`${b.providerId}${b.marketKey}`));

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={rows.length === 0} emptyMessage={text.health.empty}>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.health.tableLabel} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            {[text.health.headings.source, text.health.headings.market, text.health.headings.status, text.health.headings.latestData, text.health.headings.lastRefresh,
                                text.health.headings.items, text.health.headings.withoutAsk, text.health.headings.rejected, text.health.headings.lastFailure].map(h => <TableCell key={h}>{h}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {rows.map(source => (
                            <TableRow key={source.id.toString()}>
                                <TableCell component='th' scope='row'>{source.providerId} {source.isFixture && <FixtureChip />}</TableCell>
                                <TableCell>{marketLabel(source)}</TableCell>
                                <TableCell><StatusChip source={source} /></TableCell>
                                <TableCell><FreshnessChip observedAt={source.lastDataAt} /></TableCell>
                                <TableCell>{relative(source.lastSuccessAt)}</TableCell>
                                <TableCell align='right'>{source.itemCount ?? '—'}</TableCell>
                                <TableCell align='right'>{source.itemsWithoutAsk ?? '—'}</TableCell>
                                <TableCell align='right'>{source.rejectedRows ?? '—'}</TableCell>
                                <TableCell>
                                    {source.lastFailureAt
                                        ? <Typography variant='body2'>{format.fill(text.health.failureLine, { reason: failureLabel(source.lastFailureClass), age: relative(source.lastFailureAt) })}</Typography>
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
