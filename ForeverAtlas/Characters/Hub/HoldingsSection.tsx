// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { InventoryForWorkspace } from '../../Inventory/Holdings/Search/Search';
import { freshnessOf, newest } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** What this character holds in each observed location, including mail and own auction listings. Unobserved locations are unknown, not empty. */
export const HoldingsSection = ({ characterId, workspaceId }: HubProps) => {
    const [result] = InventoryForWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const data = result.hasData ? result.data : undefined;
    const locations = (data?.locations ?? []).filter(location => location.characterId.toString() === characterId);
    const observed = locations.filter(location => freshnessOf(location.observedAt, location.completeness) !== 'none');
    const unobserved = locations.filter(location => !observed.includes(location));
    const rows = (data?.rows ?? []).filter(row => row.characterId.toString() === characterId)
        .sort((a, b) => b.quantity - a.quantity).slice(0, top);
    const observedAt = newest(...observed.map(location => location.observedAt));
    return (
        <HubSection
            title='Holdings'
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(observedAt)}
            observedAt={observedAt}
            howToImport='No bags, bank, mail or auctions were imported. Open them in game with the addon enabled, then export again.'
            link={{ to: `/inventory?character=${characterId}`, label: 'Open Inventory' }}>
            <HubRows label='Observed locations'>
                {observed.map(location => <li key={location.location}>{location.location}: {location.distinctItems} distinct items{location.knowledge === 'stale' ? ' (stale)' : ''}{location.source ? ` · source: ${location.source}` : ''}</li>)}
            </HubRows>
            {unobserved.length > 0 && <Typography variant='body2' color='text.secondary'>Not observed: {unobserved.map(location => location.location).join(', ')}.</Typography>}
            {rows.length > 0 && (
                <HubRows label='Largest stacks'>
                    {rows.map(row => <li key={`${row.itemId}:${row.location}`}>{row.quantity.toLocaleString('en-US')} × {row.itemName ?? `Item ${row.itemId}`} ({row.location})</li>)}
                </HubRows>
            )}
        </HubSection>
    );
};
