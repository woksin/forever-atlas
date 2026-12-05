// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';

export const MailDownload = ({ workspaceId }: { workspaceId: Guid }) => (
    <AddonExportForm workspaceId={workspaceId}
        title='Addon mail export'
        description='Choose the source character and download its observed mail plan. Keep this file private. Write it with Connector, then reload the game manually. Atlas does not send mail.'
        downloadLabel='Send to addon'
        failureMessage='Could not download the mail plan. Check that the local app is running and try again.'
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/inventory/mail-routing/export', 'Mail routing', 'mail',
            'Mail routing refused the export. Check the source character and local addon key.',
            { workspaceId: workspaceId.toString(), characterId, characterKey }, signal
        )} />
);
