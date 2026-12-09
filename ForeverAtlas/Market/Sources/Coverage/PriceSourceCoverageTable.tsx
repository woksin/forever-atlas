// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { FixtureChip } from '../../MarketChips';
import { useSourcesLabels } from '../useSourcesLabels';
import { PriceSourceCoverageForScope } from './Coverage';
import '../SourcesViews.css';

export const PriceSourceCoverageTable = ({ marketKey, workspaceId }: { marketKey?: string; workspaceId?: Guid }) => {
    const { text: sources, format, dateTime: formatDateTime } = useSourcesLabels();
    const text = sources.coverage;
    const [result] = PriceSourceCoverageForScope.use({ marketKey, workspaceId });
    return <>
        <p className='sources-note'>
            {marketKey ? format.fill(text.observedIn, { market: marketKey }) : text.selectMarket}{text.vendorNote}
        </p>
        <QueryState {...result} hasData={result.hasData}>
            {result.hasData && <NativeCardTable layout='scroll' regionClassName='sources-table-region' aria-label={text.tableLabel}>
                <thead><tr>{[text.source, text.items, text.oldest, text.newest]
                    .map(heading => <th scope='col' key={heading}>{heading}</th>)}</tr></thead>
                <tbody>{result.data.map(row => <tr key={`${row.source}:${row.isFixture}`}>
                    <th scope='row'>{row.name} {row.isFixture && <FixtureChip />}</th>
                    <td>{row.itemCount.toLocaleString(format.locale)}</td>
                    <td>{formatDateTime(row.oldestObservedAt)}</td>
                    <td>{formatDateTime(row.newestObservedAt)}</td>
                </tr>)}</tbody>
            </NativeCardTable>}
        </QueryState>
    </>;
};
