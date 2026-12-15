// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Column, DataTableCore } from '@cratis/components/DataTables';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { ItemLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { ListingAskBand } from './ListingAskBand';
import { ReviewListings, type ListingReviewRow } from './ListingReviewRow';
import { listingReviewText } from './listingReviewText';
import '../AuctionsViews.css';

export const ListingReview = ({ workspaceId, names }: { workspaceId: Guid; names: ItemNames }) => {
    const text = useTranslation(listingReviewText);
    const [result] = ReviewListings.use({ workspaceId });
    const bands = {
        [ListingAskBand.below]: text.below,
        [ListingAskBand.at]: text.at,
        [ListingAskBand.above]: text.above,
        [ListingAskBand.noMarket]: text.noMarket,
    };

    return (
        <section className='auctions-section auctions-section--roomy' aria-labelledby='listing-review-title'>
            <h2 className='auctions-heading' id='listing-review-title'>{text.title}</h2>
            <p className='auctions-text auctions-muted'>{text.note}</p>
            <QueryState {...result} hasData={result.hasData} isEmpty={!result.data.length} emptyMessage={text.empty}>
                <DataTableCore data={result.data} dataKey='id' emptyMessage={text.empty} pt={{ table: { 'aria-label': text.title } }}>
                    <Column<ListingReviewRow> header={text.listing} body={row => <>
                        <strong><ItemLabel itemId={row.itemId} names={names} /></strong><br />{row.character}
                    </>} />
                    <Column<ListingReviewRow> header={text.group} body={row => row.askBand != null ? bands[row.askBand] :
                        fillTemplate(text.duration, { hours: row.durationHours ?? 0 })} />
                    <Column<ListingReviewRow> header={text.outcomes} body={row => fillTemplate(text.counts, {
                        sold: row.sold, expired: row.expired, cancelled: row.cancelled, unknown: row.unknown, active: row.active,
                    })} />
                    <Column<ListingReviewRow> header={text.pattern} body={row => row.sellThrough == null ? text.tooFew :
                        fillTemplate(text.soldOf, { sold: row.sold, settled: row.sold + row.expired + row.cancelled })} />
                </DataTableCore>
            </QueryState>
        </section>
    );
};
