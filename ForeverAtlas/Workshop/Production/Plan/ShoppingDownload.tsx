// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Checkbox, FormControlLabel, MenuItem, TextField } from '@mui/material';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';
import type { PreviewProductionPlanParameters } from '../Previewing/Previewing';

export const ShoppingDownload = ({ request }: { request: PreviewProductionPlanParameters }) => {
    const [planScope, setPlanScope] = useState('workspace');
    const [includeRestock, setIncludeRestock] = useState(false);

    return (
        <AddonExportForm workspaceId={request.workspaceId}
            title='Addon shopping-list export'
            description='Recalculate this plan using the latest observations. Choose the selected character’s stock and recipes or plan across the workspace. Both exports are private and only open on the selected character. Use Connector to write the list, then reload the game manually.'
            downloadLabel='Download shopping JSON'
            failureMessage='Could not download the shopping list. Check that the local app is running and try again.'
            options={busy => (<>
                <TextField select size='small' label='Plan scope' value={planScope} disabled={busy}
                    onChange={event => setPlanScope(event.target.value)} sx={{ minWidth: 220 }}>
                    <MenuItem value='workspace'>Whole workspace</MenuItem>
                    <MenuItem value='character'>Selected character only</MenuItem>
                </TextField>
                <FormControlLabel disabled={busy} label='Add the selected character’s restock shortfall (Inventory → Restock)'
                    control={<Checkbox checked={includeRestock} onChange={event => setIncludeRestock(event.target.checked)} />} />
            </>)}
            download={(characterId, characterKey, signal) => downloadAddonExport(
                '/api/workshop/export/shopping', 'Workshop', 'shopping',
                'Workshop refused the export. Check the plan, selected character and local addon key.',
                {
                    workspaceId: request.workspaceId.toString(), recipeId: request.recipeId, quantity: request.quantity,
                    marketKey: request.marketKey, crafterId: request.crafterId?.toString(), characterId, characterKey, planScope, includeRestock,
                }, signal
            )} />
    );
};
