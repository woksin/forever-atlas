// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useEquipmentWarnings } from '../../../Settings/EquipmentWarnings/useEquipmentWarnings';
import { agendaText } from '../../agendaText';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';

export const AgendaDownload = ({ workspaceId }: { workspaceId: string }) => {
    const { download: text } = useTranslation(agendaText);
    const id = Guid.parse(workspaceId);
    const { policy: { repairThreshold } } = useEquipmentWarnings(id);
    return (
    <AddonExportForm workspaceId={id}
        title={text.title}
        description={text.description}
        downloadLabel={text.downloadLabel}
        failureMessage={text.failure}
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/agenda/export/upcoming', 'Agenda', 'agenda',
            text.refused, { workspaceId, characterId, characterKey, repairThreshold }, signal
        )} />
    );
};
