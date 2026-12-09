// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Dialog } from '@cratis/components/Dialogs';
import type { Guid } from '@cratis/fundamentals';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { StockAgeListingsForItem, type StockAgeRow } from './Reviewing';
import { stockAgeText } from './stockAgeText';
import '../../inventory.css';

interface StockAgeDetailProps {
    workspaceId: Guid;
    row: StockAgeRow;
    label: string;
    close: () => void;
    renderBands: (itemId: number) => ReactNode;
}

export const StockAgeDetail = ({ workspaceId, row, label, close, renderBands }: StockAgeDetailProps) => {
    const text = useTranslation(stockAgeText);
    const format = useMessageFormat();
    const { characterId, itemId } = row;
    const [result] = StockAgeListingsForItem.use({ workspaceId, characterId, itemId });
    const data = result.data[0];
    const listings = data?.workspaceId?.toString() === workspaceId.toString() && data?.characterId?.toString() === characterId.toString() &&
        data?.itemId === itemId ? data.listings : [];
    return <Dialog title={format.fill(text.historyTitle, { item: label, character: row.characterName })}
        buttons={DialogButtons.Ok} okLabel={text.close} showCloseButton={false} dismissable width='min(900px, 100vw)'
        onClose={() => close()}>
        <div className='inventory-stack inventory-stack--page'>
            <div>
                <h4 className='inventory-heading'>{text.listings}</h4>
                <p className='inventory-body inventory-secondary'>{text.listingNote}</p>
                <QueryState {...result} hasData={result.hasData} isEmpty={!listings.length} emptyMessage={text.noListings}>
                    <NativeCardTable aria-label={text.listings}>
                        <thead><tr>{text.listingColumns.map(column => <th scope='col' key={column}>{column}</th>)}</tr></thead>
                        <tbody>{listings.map(listing => <tr key={listing.auctionId}>
                            <td>{format.instant(listing.firstSeenAt)}</td>
                            <td>{format.instant(listing.lastSeenAt)}</td>
                            <td>{format.number(listing.quantity)}</td>
                            <td><Money copper={listing.buyoutCopper} /></td>
                        </tr>)}</tbody>
                    </NativeCardTable>
                </QueryState>
            </div>
            <div>
                <p className='inventory-body inventory-secondary'>{text.bandNote}</p>
                {renderBands(itemId)}
            </div>
        </div>
    </Dialog>;
};
