// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';

export const SellDownload = ({ workspaceId }: { workspaceId: Guid }) => (
    <AddonExportForm workspaceId={workspaceId}
        title='Addon sell export'
        description='Recalculate and download one imported character’s Keep, Post and Vendor advice. Fixture prices and table filters are not exported. Keep this file private. Write it with Connector, then reload the game manually.'
        downloadLabel='Download sell JSON'
        failureMessage='Could not download sell advice. Check that the local app is running and try again.'
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/market/sell/export', 'Sell advisor', 'sell',
            'Sell advice refused the export. Check the character and local addon key.',
            { workspaceId: workspaceId.toString(), characterId, characterKey }, signal
        )} />
);
