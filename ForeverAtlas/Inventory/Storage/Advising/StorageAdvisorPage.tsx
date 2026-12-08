// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { designText } from '../../../Design/designText';
import { DemoChip } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { ItemPriceBands } from '../../../Market/Selling/PriceBands/PriceBandPanel';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { inventoryText } from '../../inventoryText';
import { StockAgePanel } from '../../StockAge/Reviewing/StockAgePanel';
import { SpacePlannerPanel } from '../Planning/SpacePlannerPanel';
import { StorageForWorkspace } from './Advising';
import { StorageConsolidationPanel } from './StorageConsolidationPanel';
import { StorageSpaceTable } from './StorageSpaceTable';
import { StorageVendorPanel } from './StorageVendorPanel';
import { storageText } from './storageText';
import '../../inventory.css';

const StorageWorkspace = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = StorageForWorkspace.use({ workspaceId });
    const overview = result.data[0];
    const text = useTranslation(storageText);
    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
            isSuccess={result.isSuccess} isEmpty={!overview?.characters.length} emptyMessage={text.noCharacters}>
            {overview && <>
                {overview.isDemo && <div><DemoChip /></div>}
                <SpacePlannerPanel workspaceId={workspaceId} characters={overview.characters} />
                <StorageSpaceTable characters={overview.characters} />
                <StockAgePanel workspaceId={workspaceId}
                    renderBands={itemId => <ItemPriceBands workspaceId={workspaceId} itemId={itemId} isDemo={overview.isDemo} />} />
                <StorageVendorPanel characters={overview.characters} />
                <StorageConsolidationPanel items={overview.consolidation} workspaceId={workspaceId.toString()} />
            </>}
        </QueryState>
    );
};

export const StorageAdvisorPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const text = useTranslation(storageText);
    const { page } = useTranslation(inventoryText);
    const { query } = useTranslation(designText);
    return (
        <section className='inventory-stack inventory-stack--page'>
            <h1 className='inventory-page-title'>{text.title}</h1>
            <p className='inventory-secondary'>{text.note}</p>
            {selected ? <StorageWorkspace key={selected.id.toString()} workspaceId={selected.id} /> : isFailed
                ? <Message severity='error' text={query.failure} />
                : <p role='status' className='inventory-secondary'>{isLoading ? page.loading : page.noWorkspace}</p>}
        </section>
    );
};
