// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Tag } from '@cratis/components/Display';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { AllSourceHealth, SourceHealth } from './Health';
import { QueryState } from '../../../Design/QueryState';
import { FixtureChip, FreshnessChip } from '../../MarketChips';
import { useSourcesLabels } from '../useSourcesLabels';
import { useStateIcon } from '../../../Design/StateIcon';
import '../SourcesViews.css';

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
        return <Tag rounded icon={icon} severity='danger' value={format.fill(text.health.failing, { reason: failure(source.lastFailureClass) })} />;
    }
    return source.lastSuccessAt
        ? <Tag rounded icon={icon} severity='success' value={text.health.lastOk} />
        : <Tag rounded icon={icon} severity='secondary' value={text.health.neverSucceeded} />;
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
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={rows.length === 0} emptyMessage={text.health.empty}>
            <NativeCardTable layout='scroll' regionClassName='sources-table-region' aria-label={text.health.tableLabel}>
                <thead>
                    <tr>
                        {[text.health.headings.source, text.health.headings.market, text.health.headings.status, text.health.headings.latestData, text.health.headings.lastRefresh,
                            text.health.headings.items, text.health.headings.withoutAsk, text.health.headings.rejected, text.health.headings.lastFailure].map(h => <th scope='col' key={h}>{h}</th>)}
                    </tr>
                </thead>
                <tbody>
                    {rows.map(source => (
                        <tr key={source.id.toString()}>
                            <th scope='row'>{source.providerId} {source.isFixture && <FixtureChip />}</th>
                            <td>{marketLabel(source)}</td>
                            <td><StatusChip source={source} /></td>
                            <td><FreshnessChip observedAt={source.lastDataAt} /></td>
                            <td>{relative(source.lastSuccessAt)}</td>
                            <td className='sources-number'>{source.itemCount ?? '—'}</td>
                            <td className='sources-number'>{source.itemsWithoutAsk ?? '—'}</td>
                            <td className='sources-number'>{source.rejectedRows ?? '—'}</td>
                            <td>
                                {source.lastFailureAt
                                    ? format.fill(text.health.failureLine, { reason: failureLabel(source.lastFailureClass), age: relative(source.lastFailureAt) })
                                    : '—'}
                            </td>
                        </tr>
                    ))}
                </tbody>
            </NativeCardTable>
        </QueryState>
    );
};
