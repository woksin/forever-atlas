// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Checkbox } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';
import type { PreviewProductionPlanParameters } from '../Previewing/Previewing';
import { workshopText } from '../../workshopText';
import '../../workshop.css';

export const ShoppingDownload = ({ request }: { request: PreviewProductionPlanParameters }) => {
    const { addon: text } = useTranslation(workshopText);
    const planScopeId = useId();
    const [planScope, setPlanScope] = useState('workspace');
    const [includeRestock, setIncludeRestock] = useState(false);

    return (
        <AddonExportForm workspaceId={request.workspaceId}
            title={text.title}
            description={text.description}
            downloadLabel={text.download}
            failureMessage={text.failure}
            options={busy => (<>
                <div className='workshop-field'>
                    <label id={`${planScopeId}-label`} htmlFor={planScopeId} className='workshop-field__label'>{text.planScope}</label>
                    <Dropdown<string | null> id={planScopeId} aria-labelledby={`${planScopeId}-label`} className='workshop-dropdown' placeholder=''
                        value={planScope} disabled={busy} onChange={next => setPlanScope(next ?? planScope)}
                        options={[{ value: 'workspace', label: text.wholeWorkspace }, { value: 'character', label: text.selectedCharacter }]} />
                </div>
                <Checkbox disabled={busy} label={text.restock} checked={includeRestock} onChange={setIncludeRestock} />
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
