// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../Export/AddonExportForm';
import { downloadAddonExport } from '../Export/downloadAddonExport';

export const TargetsDownload = ({ workspaceId, initialCharacterId }: { workspaceId: Guid; initialCharacterId?: string }) => (
    <AddonExportForm key={`${workspaceId}:${initialCharacterId ?? ''}`} workspaceId={workspaceId} initialCharacterId={initialCharacterId}
        title='Addon targets export'
        description='Download restock targets and recorded attempts at open drop targets for one imported character. Any drop chance is your estimate. Keep the file private. Run Connector write-targets --from targets.json, then reload the game manually.'
        downloadLabel='Send to addon'
        failureMessage='Could not download targets. Check that the local app is running and try again.'
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/addon/targets/export', 'Targets export', 'targets',
            'The export was refused. Check the character and local addon key.',
            { workspaceId: workspaceId.toString(), characterId, characterKey }, signal
        )} />
);
