// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Stack, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { AlertsInMarket } from './Listing';
import { AlertRow } from './AlertRow';

interface AlertInboxProps {
    workspaceId: string;
    marketKey: string;
}

export const AlertInbox = ({ workspaceId, marketKey }: AlertInboxProps) => {
    const [result] = AlertsInMarket.use({ workspaceId: Guid.parse(workspaceId), marketKey });
    const names = useItemNames(Guid.parse(workspaceId));
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId && row.marketKey === marketKey);

    return (
        <Stack component='section' aria-labelledby='watchlist-alerts-title' spacing={1.5}>
            <Typography id='watchlist-alerts-title' variant='h6' component='h2'>Watchlist alert inbox</Typography>
            <Typography variant='body2' color='text.secondary'>
                This inbox compares the latest observed ask with your thresholds. Only observations up to four hours old can alert.
                Acknowledging clears that observation; snoozing also silences the item for the next 24 hours.
            </Typography>
            <QueryState {...result} isEmpty={!rows.length} emptyMessage='No watchlist thresholds in this workspace and market. Set one on a watched item’s detail page.'>
                <Stack component='ul' spacing={1} sx={{ p: 0, m: 0, listStyle: 'none' }}>
                    {rows.map(row => <AlertRow key={`${row.itemId}:${row.observationKey ?? ''}`} row={row} names={names} />)}
                </Stack>
            </QueryState>
        </Stack>
    );
};
