// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';

export const AgendaDownload = ({ workspaceId }: { workspaceId: string }) => (
    <AddonExportForm workspaceId={Guid.parse(workspaceId)}
        title='Addon agenda export'
        description='Download upcoming dates for one character. This private file includes applicable reminder and gold-goal labels. Use Connector to write it to the addon, then reload the game manually.'
        downloadLabel='Download agenda JSON'
        failureMessage='Could not download the agenda. Check that the local app is running and try again.'
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/agenda/export/upcoming', 'Agenda', 'agenda',
            'Agenda refused the export. Check the selected character and local addon key.', { workspaceId, characterId, characterKey }, signal
        )} />
);
