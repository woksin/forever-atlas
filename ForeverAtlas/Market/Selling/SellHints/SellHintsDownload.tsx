// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';
import { sellText } from '../sellText';

export const SellHintsDownload = ({ workspaceId }: { workspaceId: Guid }) => {
    const { hintDownload: text } = useTranslation(sellText);
    return <AddonExportForm workspaceId={workspaceId}
        title={text.title}
        description={text.description}
        downloadLabel={text.label}
        failureMessage={text.failure}
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/market/sell/hints/export', text.title, 'sell-hints', text.refused,
            { workspaceId: workspaceId.toString(), characterId, characterKey }, signal
        )} />;
};
