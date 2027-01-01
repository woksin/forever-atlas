// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';
import { inventoryText } from '../../inventoryText';

export const MailDownload = ({ workspaceId }: { workspaceId: Guid }) => {
    const { mail: { export: text } } = useTranslation(inventoryText);
    const [choice, setChoice] = useState<boolean>();
    return (
    <AddonExportForm workspaceId={workspaceId}
        title={text.title}
        fold={{ choice, onChoose: setChoice }}
        description={text.description}
        downloadLabel={text.downloadLabel}
        failureMessage={text.failure}
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/inventory/mail-routing/export', 'Mail routing', 'mail',
            text.refused,
            { workspaceId: workspaceId.toString(), characterId, characterKey }, signal
        )} />
    );
};
