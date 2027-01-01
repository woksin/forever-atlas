// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { addonText } from '../addonText';
import { AddonExportForm } from '../Export/AddonExportForm';
import { downloadAddonExport } from '../Export/downloadAddonExport';

export const TargetsDownload = ({ workspaceId, initialCharacterId, fold }: {
    workspaceId: Guid; initialCharacterId?: string; fold?: Parameters<typeof AddonExportForm>[0]['fold'];
}) => {
    const { targets: text } = useTranslation(addonText);
    return (
    <AddonExportForm key={`${workspaceId}:${initialCharacterId ?? ''}`} workspaceId={workspaceId} initialCharacterId={initialCharacterId}
        title={text.title}
        fold={fold}
        description={text.description}
        downloadLabel={text.download}
        failureMessage={text.failure}
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/addon/targets/export', 'Targets export', 'targets',
            text.refused,
            { workspaceId: workspaceId.toString(), characterId, characterKey }, signal
        )} />
    );
};
