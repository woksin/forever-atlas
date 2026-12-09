// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';
import { opportunitiesText } from '../opportunitiesText';

export const OpportunityChecklistDownload = ({ workspaceId }: { workspaceId: Guid }) => {
    const { checklist: text } = useTranslation(opportunitiesText);
    return <AddonExportForm workspaceId={workspaceId}
        title={text.title}
        description={text.description}
        downloadLabel={text.label}
        failureMessage={text.failure}
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/market/opportunities/checklist/export', text.title, 'opportunity-checklist', text.refused,
            { workspaceId: workspaceId.toString(), characterId, characterKey }, signal
        )} />;
};
