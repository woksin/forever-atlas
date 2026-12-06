// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Typography } from '@mui/material';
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

const StorageWorkspace = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = StorageForWorkspace.use({ workspaceId });
    const overview = result.data[0];
    const text = useTranslation(storageText);
    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
            isSuccess={result.isSuccess} isEmpty={!overview?.characters.length} emptyMessage={text.noCharacters}>
            {overview && <>
                {overview.isDemo && <Box><DemoChip /></Box>}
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
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2, minWidth: 0 }}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.note}</Typography>
            {selected ? <StorageWorkspace key={selected.id.toString()} workspaceId={selected.id} /> : isFailed
                ? <Alert severity='error'>{query.failure}</Alert>
                : <Typography role='status' color='text.secondary'>{isLoading ? page.loading : page.noWorkspace}</Typography>}
        </Box>
    );
};
