// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { NativeCardTable } from '../../../Design/NativeCardTable';
import { ProviderCoverage } from './History';
import { FixtureChip } from '../../MarketChips';
import { usePricesLabels } from '../usePricesLabels';
import '../PricesViews.css';

/** What each source contributed to this item's series: span, counts, schema version and evidence type. */
export const ProviderCoverageTable = ({ coverage }: { coverage: ProviderCoverage[] }) => {
    const { text, dateTime: formatDateTime } = usePricesLabels();
    const headings = text.coverage.headings;
    return (
        <NativeCardTable layout='scroll' regionClassName='prices-table-region' aria-label={text.coverage.tableLabel}>
            <thead>
                <tr>
                    {[headings.source, headings.evidence, headings.first, headings.latest, headings.snapshots, headings.withoutAsk, headings.lastRetrieved, headings.schema].map(h => <th scope='col' key={h}>{h}</th>)}
                </tr>
            </thead>
            <tbody>
                {coverage.map(row => (
                    <tr key={row.providerId}>
                        <th scope='row'>{row.providerId} {row.isFixture && <FixtureChip />}</th>
                        <td>{row.factType || text.coverage.unknown}</td>
                        <td>{formatDateTime(row.firstObservedAt)}</td>
                        <td>{formatDateTime(row.lastObservedAt)}</td>
                        <td className='prices-number'>{row.snapshotCount}</td>
                        <td className='prices-number'>{row.snapshotsWithoutAsk}</td>
                        <td>{formatDateTime(row.lastRetrievedAt)}</td>
                        <td>{row.schemaVersion || text.coverage.unknown}</td>
                    </tr>
                ))}
            </tbody>
        </NativeCardTable>
    );
};
