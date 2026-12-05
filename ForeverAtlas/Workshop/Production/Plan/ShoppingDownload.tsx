// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Checkbox, FormControlLabel, MenuItem, TextField } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';
import type { PreviewProductionPlanParameters } from '../Previewing/Previewing';
import { workshopText } from '../../workshopText';

export const ShoppingDownload = ({ request }: { request: PreviewProductionPlanParameters }) => {
    const { addon: text } = useTranslation(workshopText);
    const [planScope, setPlanScope] = useState('workspace');
    const [includeRestock, setIncludeRestock] = useState(false);

    return (
        <AddonExportForm workspaceId={request.workspaceId}
            title={text.title}
            description={text.description}
            downloadLabel={text.download}
            failureMessage={text.failure}
            options={busy => (<>
                <TextField select size='small' label={text.planScope} value={planScope} disabled={busy}
                    onChange={event => setPlanScope(event.target.value)} sx={{ minWidth: 220 }}>
                    <MenuItem value='workspace'>{text.wholeWorkspace}</MenuItem>
                    <MenuItem value='character'>{text.selectedCharacter}</MenuItem>
                </TextField>
                <FormControlLabel disabled={busy} label={text.restock}
                    control={<Checkbox checked={includeRestock} onChange={event => setIncludeRestock(event.target.checked)} />} />
            </>)}
            download={(characterId, characterKey, signal) => downloadAddonExport(
                '/api/workshop/export/shopping', 'Workshop', 'shopping',
                text.refused,
                {
                    workspaceId: request.workspaceId.toString(), recipeId: request.recipeId, quantity: request.quantity,
                    marketKey: request.marketKey, crafterId: request.crafterId?.toString(), characterId, characterKey, planScope, includeRestock,
                }, signal
            )} />
    );
};
