// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import type { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { AuctionsInWorkspace } from './Monitoring';
import { OwnAuctionRow } from './OwnAuctionRow';
import { RelistExport } from './RelistExport';
import { defaultCopperStep } from './relistPrice';
import { useAuctionLabels } from './useAuctionLabels';
import { useRelistStep } from './useRelistStep';
import '../AuctionsViews.css';

export const MyAuctions = ({ workspaceId, names }: { workspaceId: Guid; names: ItemNames }) => {
    const { text, format } = useAuctionLabels();
    const [result] = AuctionsInWorkspace.use({ workspaceId });
    const { draft, step, changeStep, saveFailed } = useRelistStep(workspaceId.toString());
    const rows = result.data;

    return (
        <section className='auctions-section auctions-section--roomy' aria-labelledby='my-auctions-title'>
            <h2 className='auctions-heading' id='my-auctions-title'>{text.page.title}</h2>
            <p className='auctions-text auctions-muted'>{text.page.note}</p>
            <p className='auctions-text auctions-muted'>{text.page.comparisonNote}</p>
            <LabeledTextInput
                label={text.page.offset}
                value={draft}
                onChange={changeStep}
                invalid={step === undefined}
                error={step === undefined ? text.page.offsetInvalid : undefined}
                help={step === undefined ? undefined : format.fill(text.page.offsetHint, { default: defaultCopperStep })}
                inputMode='numeric'
                className='auctions-offset'
            />
            {saveFailed && <p className='auctions-text' role='status'>{text.page.saveFailed}</p>}
            <QueryState {...result} hasData={result.hasData} isEmpty={!rows.length} emptyMessage={text.page.empty}>
                <NativeCardTable layout='brief' aria-label={text.page.tableLabel} regionClassName='auctions-table-region'>
                    <thead>
                        <tr>
                            <th scope='col'>{text.page.headings.listing}</th>
                            <th scope='col' className='auctions-number'>{text.page.headings.ownBuyout}</th>
                            <th scope='col'>{text.page.headings.minimumAsk}</th>
                            <th scope='col'>{text.page.headings.comparison}</th>
                            <th scope='col' className='auctions-number'>{text.page.headings.suggested}</th>
                            <th scope='col'>{text.page.headings.expiry}</th>
                        </tr>
                    </thead>
                    <tbody>{rows.map(row => <OwnAuctionRow key={row.listing.key} row={row} step={step} names={names} />)}</tbody>
                </NativeCardTable>
                <RelistExport rows={rows} step={step} />
            </QueryState>
        </section>
    );
};
