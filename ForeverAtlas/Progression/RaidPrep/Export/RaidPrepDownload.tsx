// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';
import { raidPrepText } from '../raidPrepText';

export const RaidPrepDownload = ({ workspaceId }: { workspaceId: string }) => {
    const { download: text } = useTranslation(raidPrepText);
    return (
    <AddonExportForm workspaceId={Guid.parse(workspaceId)}
        title={text.title}
        description={text.description}
        downloadLabel={text.label}
        failureMessage={text.failure}
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/progression/raid-prep/export', 'Raid prep', 'raidprep',
            text.refusal,
            { workspaceId, characterId, characterKey }, signal
        )} />
    );
};
