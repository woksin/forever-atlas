// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { watchlistText } from '../watchlistText';
import { AlertsInMarket } from './Listing';
import { AlertRow } from './AlertRow';
import '../Watchlist.css';

interface AlertInboxProps {
    workspaceId: string;
    marketKey: string;
}

export const AlertInbox = ({ workspaceId, marketKey }: AlertInboxProps) => {
    const text = useTranslation(watchlistText).inbox;
    const [result] = AlertsInMarket.use({ workspaceId: Guid.parse(workspaceId), marketKey });
    const names = useItemNames(Guid.parse(workspaceId));
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId && row.marketKey === marketKey);

    return (
        <section aria-labelledby='watchlist-alerts-title' className='watchlist-panel'>
            <h2 id='watchlist-alerts-title' className='watchlist-title'>{text.title}</h2>
            <p className='watchlist-hint'>{text.explanation}</p>
            <QueryState {...result} hasData={result.hasData} isEmpty={!rows.length} emptyMessage={text.empty}>
                <ul className='watchlist-list'>
                    {rows.map(row => <AlertRow key={`${row.itemId}:${row.observationKey ?? ''}`} row={row} names={names} />)}
                </ul>
            </QueryState>
        </section>
    );
};
