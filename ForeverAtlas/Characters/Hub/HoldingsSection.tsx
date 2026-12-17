// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { InventoryForWorkspace } from '../../Inventory/Holdings/Search/Search';
import { useInventoryLabels } from '../../Inventory/useInventoryLabels';
import { LiquidationPanel } from '../../Inventory/Valuation/Liquidation/LiquidationPanel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { charactersText } from '../charactersText';
import { freshnessOf, newest } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** What this character holds in each observed location, including mail and own auction listings. Unobserved locations are unknown, not empty. */
export const HoldingsSection = ({ characterId, workspaceId }: HubProps) => {
    const { hub: { holdings: text } } = useTranslation(charactersText);
    const format = useMessageFormat();
    const { text: inventory } = useInventoryLabels();
    const [result] = InventoryForWorkspace.use({ workspaceId: Guid.parse(workspaceId), characterId: Guid.parse(characterId), view: 'holdings', largestFirst: true, offset: 0, limit: top });
    const data = result.isReady && result.hasData ? result.data : undefined;
    const locations = (data?.locations ?? []).filter(location => location.characterId.toString() === characterId);
    const observed = locations.filter(location => freshnessOf(location.observedAt, location.completeness) !== 'none');
    const unobserved = locations.filter(location => !observed.includes(location));
    const rows = data?.rows ?? [];
    const observedAt = newest(...observed.map(location => location.observedAt));
    return (
        <HubSection
            title={text.title}
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(observedAt)}
            observedAt={observedAt}
            howToImport={text.howToImport}
            footer={<LiquidationPanel workspaceId={Guid.parse(workspaceId)} characterId={Guid.parse(characterId)} revision={observedAt?.toString()} />}
            link={{ to: `/inventory?character=${characterId}`, label: text.open }}>
            <HubRows label={text.observedLocations}>
                {observed.map(location => <li key={location.location}>{format.fill(text.location, { location: location.location, count: location.distinctItems, stale: location.knowledge === 'stale' ? text.staleFlag : '', source: location.source ? format.fill(text.sourceFlag, { source: location.source }) : '' })}</li>)}
            </HubRows>
            {unobserved.length > 0 && <p className='hub-section__text hub-section__text--secondary'>{format.fill(text.notObserved, { locations: unobserved.map(location => location.location).join(', ') })}</p>}
            {data && rows.length > 0 && <>
                <HubRows label={text.largestStacks}>
                    {rows.map((row, index) => <li key={`${row.itemId}:${row.location}:${index}`}>{format.fill(text.stack, { quantity: row.quantity.toLocaleString(format.locale), item: row.itemName ?? format.fill(text.itemFallback, { id: row.itemId }), location: row.location })}</li>)}
                </HubRows>
                <p className='hub-section__text hub-section__text--secondary'>{format.fill(inventory.view.showing, { shown: rows.length, total: data.totalRowCount })}</p>
            </>}
        </HubSection>
    );
};
