// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useEquipmentWarnings } from '../../../Settings/EquipmentWarnings/useEquipmentWarnings';
import { EncounterPrepInWorkspace } from '../../../Progression/EncounterPrep/Listing/Listing';
import { encounterPrepText } from '../../../Progression/EncounterPrep/encounterPrepText';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { agendaText } from '../../agendaText';
import { AddonExportForm } from '../../../Addon/Export/AddonExportForm';
import { downloadAddonExport } from '../../../Addon/Export/downloadAddonExport';

export const AgendaDownload = ({ workspaceId }: { workspaceId: string }) => {
    const { download: text } = useTranslation(agendaText);
    const notesText = useTranslation(encounterPrepText);
    const id = Guid.parse(workspaceId);
    const [notes] = EncounterPrepInWorkspace.use({ workspaceId: id });
    const [selected, setSelected] = useState('');
    const rows = notes.isAuthorized && notes.isSuccess && notes.hasData
        ? notes.data.filter(row => row.workspaceId.toString() === workspaceId) : [];
    const encounterNoteId = rows.find(row => row.id === selected)?.id;
    const { policy: { repairThreshold } } = useEquipmentWarnings(id);
    return (
    <AddonExportForm workspaceId={id}
        title={text.title}
        description={text.description}
        downloadLabel={text.downloadLabel}
        failureMessage={text.failure}
        options={busy => rows.length > 0 && <TextField select size='small' label={notesText.exportOption}
            value={encounterNoteId ?? ''} disabled={busy} onChange={event => setSelected(event.target.value)}
            helperText={notesText.exportHelp} fullWidth>
            <MenuItem value=''>{notesText.omit}</MenuItem>
            {rows.map(({ id, note }) => <MenuItem key={id} value={id}>{fillTemplate(notesText.entry, { ...note.key })}</MenuItem>)}
        </TextField>}
        download={(characterId, characterKey, signal) => downloadAddonExport(
            '/api/agenda/export/upcoming', 'Agenda', 'agenda',
            text.refused, { workspaceId, characterId, characterKey, repairThreshold, encounterNoteId }, signal
        )} />
    );
};
