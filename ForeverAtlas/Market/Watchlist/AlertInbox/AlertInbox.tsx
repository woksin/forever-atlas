// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Stack, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { watchlistText } from '../watchlistText';
import { AlertsInMarket } from './Listing';
import { AlertRow } from './AlertRow';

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
        <Stack component='section' aria-labelledby='watchlist-alerts-title' spacing={1.5}>
            <Typography id='watchlist-alerts-title' variant='h6' component='h2'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.explanation}            </Typography>
            <QueryState {...result} isEmpty={!rows.length} emptyMessage={text.empty}>
                <Stack component='ul' spacing={1} sx={{ p: 0, m: 0, listStyle: 'none' }}>
                    {rows.map(row => <AlertRow key={`${row.itemId}:${row.observationKey ?? ''}`} row={row} names={names} />)}
                </Stack>
            </QueryState>
        </Stack>
    );
};
