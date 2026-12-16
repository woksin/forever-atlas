// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import type { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useListingCaps } from '../../ListingCaps';
import { useAuctionLabels } from '../Monitoring/useAuctionLabels';
import { RelistWorklistInWorkspace } from './RelistWorklist';
import { RelistWorklistRow } from './RelistWorklistRow';
import { worklistText } from './worklistText';
import '../AuctionsViews.css';

export const RelistWorklistPanel = ({ workspaceId, names }: { workspaceId: Guid; names: ItemNames }) => {
    const titleId = useId();
    const text = useTranslation(worklistText);
    const { text: auctions, format } = useAuctionLabels();
    const [result] = RelistWorklistInWorkspace.use({ workspaceId });
    const caps = useListingCaps(workspaceId);
    const data = result.isReady && result.hasData ? result.data : undefined;
    const rows = data?.rows ?? [];
    const headings = auctions.page.headings;

    return <section className='auctions-section' aria-labelledby={titleId}>
        <h2 className='auctions-heading' id={titleId}>{text.title}</h2>
        <QueryState {...result} hasData={result.hasData} isEmpty={!rows.length} emptyMessage={text.empty}>
            {data && rows.length > 0 && <>
                <p className='auctions-text auctions-muted'>
                    {format.fill(text.scope, { hours: data.endingSoonHours })}
                </p>
                <p className='auctions-text auctions-muted'>{text.ranking}</p>
                <p className='auctions-text auctions-muted'>
                    {format.fill(text.history, { days: data.sellThroughWindowDays, minimum: data.minimumOutcomes })}
                </p>
                <NativeCardTable aria-labelledby={titleId} regionClassName='auctions-table-region'>
                    <thead><tr>
                        <th scope='col'>{headings.listing}</th>
                        <th scope='col'>{text.review}</th>
                        <th scope='col' className='auctions-number'>{headings.ownBuyout}</th>
                        <th scope='col'>{headings.minimumAsk}</th>
                        <th scope='col' className='auctions-number'>{text.value}</th>
                        <th scope='col'>{text.sellThrough}</th>
                    </tr></thead>
                    <tbody>{rows.map(row => <RelistWorklistRow key={row.listing.key} row={row} names={names} caps={caps} />)}</tbody>
                </NativeCardTable>
            </>}
        </QueryState>
    </section>;
};
