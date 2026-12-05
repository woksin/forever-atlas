// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';

export const RaidPrepDownload = ({ workspaceId }: { workspaceId: string }) => (
    <AddonExportForm workspaceId={Guid.parse(workspaceId)}
        title='Addon raid prep export'
        description='Download one character’s assigned checklists, inventory observations and manual check states. Keep this file private. Use Connector to write it to the addon, then reload the game manually.'
        downloadLabel='Download raid prep JSON'
        failureMessage='Could not download raid prep. Check that the local app is running and try again.'
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/progression/raid-prep/export', 'Raid prep', 'raidprep',
            'Raid prep refused the export. Check the selected character and local addon key.',
            { workspaceId, characterId, characterKey }, signal
        )} />
);
