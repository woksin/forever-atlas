// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Typography } from '@mui/material';
import { FarmSessionSource } from '../../FarmSessionSource';
import { formatInstant, formatOptionalCopper } from '../../money';
import { ItemLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import type { AddonFarmSessionPreview, AddonFarmSessionPreviewRow } from '../PreviewingAddon/PreviewingAddon';
import type { Guid } from '@cratis/fundamentals';
import { WhereToGetIt } from '../../LootLog/Listing/WhereToGetIt';

type ReviewProps = {
    workspaceId: Guid;
    fileName: string;
    preview: AddonFarmSessionPreview;
    names?: ItemNames;
    journalSessionIds: ReadonlySet<string>;
    acceptedIds: ReadonlySet<string>;
    busy: boolean;
    onImport: (row: AddonFarmSessionPreviewRow) => void;
};

export const AddonSessionReview = ({ fileName, preview, journalSessionIds, acceptedIds, busy, onImport, names, workspaceId }: ReviewProps) => (
    <>
        <Typography variant='subtitle1'>Preview: {fileName}</Typography>
        {preview.warnings.length > 0 && (
            <Alert severity='warning'>
                <Box component='ul' sx={{ m: 0, pl: 2 }}>
                    {preview.warnings.map(warning => <li key={warning}>{warning}</li>)}
                </Box>
            </Alert>
        )}
        {preview.sessions.length === 0 ? <Alert severity='info'>No supported saved sessions were found in this file.</Alert> : (
            <Box component='ul' aria-label='Saved addon sessions' sx={{ listStyle: 'none', display: 'grid', gap: 1.5, m: 0, p: 0 }}>
                {preview.sessions.map(row => {
                    const id = row.sessionId.toString();
                    return (
                        <SessionRow
                            key={id}
                            row={row}
                            names={names}
                            workspaceId={workspaceId}
                            imported={row.alreadyImported || journalSessionIds.has(id)}
                            awaitingJournal={acceptedIds.has(id)}
                            busy={busy}
                            onImport={() => onImport(row)}
                        />
                    );
                })}
            </Box>
        )}
    </>
);

type RowProps = {
    workspaceId: Guid;
    row: AddonFarmSessionPreviewRow;
    names?: ItemNames;
    imported: boolean;
    awaitingJournal: boolean;
    busy: boolean;
    onImport: () => void;
};

const SessionRow = (props: RowProps) => {
    const { report } = props.row;
    if (report.source === FarmSessionSource.lootAppraiserReloaded) {
        return (
            <Box component='li' sx={{ display: 'grid', gap: 0.5, borderTop: 1, borderColor: 'divider', pt: 1.5 }}>
                <Typography variant='subtitle2' component='h3'>LootAppraiser Reloaded · {report.characterName}</Typography>
                <Typography variant='body2'>Started {formatInstant(report.startedAt)} · Saved through {formatInstant(report.endedAt)}</Typography>
                <Typography variant='body2'>Reported active time: {report.activeSeconds.toLocaleString()} seconds</Typography>
                <Typography variant='body2'>{report.observationNotes.join(' ')}</Typography>
                <SessionImportAction {...props} />
            </Box>
        );
    }

    const ended = formatInstant(report.endedAt);

    return (
        <Box component='li' sx={{ display: 'grid', gap: 0.5, borderTop: 1, borderColor: 'divider', pt: 1.5 }}>
            <Typography variant='subtitle2' component='h3'>{report.characterName} · Ended {ended}</Typography>
            <Typography variant='body2'>Started {formatInstant(report.startedAt)} · Active time: {report.activeSeconds.toLocaleString()} seconds</Typography>
            <Typography variant='body2'>Net purse movement (not profit): {formatOptionalCopper(report.purseDeltaCopper)}</Typography>
            <Typography variant='body2'>Manual cost: {formatOptionalCopper(report.manualCostCopper)}</Typography>
            {report.loot.length > 0 ? (
                <>
                    <Typography variant='body2'>Observed bag gains (unpriced)</Typography>
                    <Box component='ul' sx={{ m: 0, pl: 3 }}>
                        {report.loot.map(line => (
                            <Box component='li' key={line.itemId}>
                                <Typography variant='body2'><ItemLabel itemId={line.itemId} names={props.names} /> × {line.quantity.toLocaleString()}</Typography>
                                <WhereToGetIt workspaceId={props.workspaceId} itemId={line.itemId} />
                            </Box>
                        ))}
                    </Box>
                </>
            ) : <Typography variant='body2'>No bag gains reported.</Typography>}
            {report.note && <Typography variant='body2'>Addon note: {report.note}</Typography>}
            <Box component='details'>
                <Typography component='summary' variant='body2'>Observation notes</Typography>
                <Typography variant='body2'>{report.observationNotes.join(' ')}</Typography>
            </Box>
            <SessionImportAction {...props} />
        </Box>
    );
};

const SessionImportAction = ({ row, imported, awaitingJournal, busy, onImport }: RowProps) => {
    if (imported) return <Typography variant='body2' color='text.secondary' role='status'>Already in this workspace’s journal.</Typography>;
    if (row.report.source !== FarmSessionSource.lootAppraiserReloaded && !row.characterInWorkspace) {
        return <Alert severity='warning'>This character is not in this workspace. Import their account observations here first, then select the file again.</Alert>;
    }
    if (awaitingJournal) return <Typography role='status' variant='body2'>Import accepted. Waiting for the journal…</Typography>;

    return (
        <Button
            variant='outlined'
            size='small'
            sx={{ justifySelf: 'start' }}
            aria-label={`Import session for ${row.report.characterName}, ended ${formatInstant(row.report.endedAt)}`}
            disabled={busy}
            onClick={onImport}
        >
            Import session
        </Button>
    );
};
