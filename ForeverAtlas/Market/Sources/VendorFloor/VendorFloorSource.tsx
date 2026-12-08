// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { VendorFloorEvidence } from '../../../Economy/Pricing/VendorFloorEvidence';
import { useSourcesLabels } from '../useSourcesLabels';
import { VendorFloorsInWorkspace } from '../../../Inventory/ItemCatalog/VendorFloor/VendorFloor';
import '../SourcesViews.css';

export const VendorFloorSource = ({ workspaceId }: { workspaceId: Guid }) => {
    const { text: sources, format } = useSourcesLabels();
    const text = sources.vendor;
    const [result] = VendorFloorsInWorkspace.use({ workspaceId });
    return <>
        <p className='sources-note'>{text.explanation}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && result.data.length === 0} emptyMessage={text.empty}>
            {result.data.length > 0 && <NativeCardTable layout='scroll' regionClassName='sources-table-region sources-table-region--short' aria-label={text.tableLabel}>
                <thead><tr><th scope='col'>{text.item}</th><th scope='col'>{text.perUnit}</th><th scope='col'>{text.evidence}</th></tr></thead>
                <tbody>{result.data.map(({ itemName, quote }) => (
                    <tr key={quote.itemId}>
                        <th scope='row'>{format.fill(text.itemLine, { item: itemName, id: quote.itemId })}</th>
                        <td><Money copper={quote.unitCopper} /></td>
                        <td><VendorFloorEvidence quote={quote} /></td>
                    </tr>
                ))}</tbody>
            </NativeCardTable>}
        </QueryState>
    </>;
};
