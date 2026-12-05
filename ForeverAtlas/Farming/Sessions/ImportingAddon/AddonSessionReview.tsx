// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Typography } from '@mui/material';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { FarmSessionSource } from '../../FarmSessionSource';
import { formatInstant, formatOptionalCopper } from '../../money';
import { ItemLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import type { AddonFarmSessionPreview, AddonFarmSessionPreviewRow } from '../PreviewingAddon/PreviewingAddon';
import type { Guid } from '@cratis/fundamentals';
import { WhereToGetIt } from '../../LootLog/Listing/WhereToGetIt';
import { sourceLabels, sourceYieldText } from '../Journal/sourceYieldText';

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

export const AddonSessionReview = ({ fileName, preview, journalSessionIds, acceptedIds, busy, onImport, names, workspaceId }: ReviewProps) => {
    const { addonReview: text } = useTranslation(farmingText);
    return (
    <>
        <Typography variant='subtitle1'>{fillTemplate(text.preview, { file: fileName })}</Typography>
        {preview.warnings.length > 0 && (
            <Alert severity='warning'>
                <Box component='ul' sx={{ m: 0, pl: 2 }}>
                    {preview.warnings.map(warning => <li key={warning}>{warning}</li>)}
                </Box>
            </Alert>
        )}
        {preview.sessions.length === 0 ? <Alert severity='info'>{text.none}</Alert> : (
            <Box component='ul' aria-label={text.listLabel} sx={{ listStyle: 'none', display: 'grid', gap: 1.5, m: 0, p: 0 }}>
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
};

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
    const { common, addonReview: text } = useTranslation(farmingText);
    const receipts = useTranslation(sourceYieldText);
    const kinds = sourceLabels(receipts);
    const locale = useLocale()?.formatLocale;
    const when = (value: Date | string | undefined) => formatInstant(value, common.unknown, locale);
    if (report.source === FarmSessionSource.lootAppraiserReloaded) {
        return (
            <Box component='li' sx={{ display: 'grid', gap: 0.5, borderTop: 1, borderColor: 'divider', pt: 1.5 }}>
                <Typography variant='subtitle2' component='h3'>{fillTemplate(text.lootAppraiserTitle, { character: report.characterName })}</Typography>
                <Typography variant='body2'>{fillTemplate(text.startedSaved, { started: when(report.startedAt), ended: when(report.endedAt) })}</Typography>
                <Typography variant='body2'>{fillTemplate(text.reportedActive, { seconds: report.activeSeconds.toLocaleString(locale) })}</Typography>
                <Typography variant='body2'>{report.observationNotes.join(' ')}</Typography>
                <SessionImportAction {...props} />
            </Box>
        );
    }

    const ended = when(report.endedAt);

    return (
        <Box component='li' sx={{ display: 'grid', gap: 0.5, borderTop: 1, borderColor: 'divider', pt: 1.5 }}>
            <Typography variant='subtitle2' component='h3'>{fillTemplate(text.endedTitle, { character: report.characterName, ended })}</Typography>
            <Typography variant='body2'>{fillTemplate(text.startedActive, { started: when(report.startedAt), seconds: report.activeSeconds.toLocaleString(locale) })}</Typography>
            <Typography variant='body2'>{fillTemplate(text.purse, { value: formatOptionalCopper(report.purseDeltaCopper, common.unknown, locale) })}</Typography>
            <Typography variant='body2'>{fillTemplate(text.manualCost, { value: formatOptionalCopper(report.manualCostCopper, common.unknown, locale) })}</Typography>
            {report.loot.length > 0 ? (
                <>
                    {report.loot.some(line => !line.sourceKind) && <Typography variant='body2'>{text.bagGains}</Typography>}
                    {report.loot.some(line => line.sourceKind) && <Typography variant='body2'>{receipts.receipt}</Typography>}
                    <Box component='ul' sx={{ m: 0, pl: 3 }}>
                        {report.loot.map((line, index) => (
                            <Box component='li' key={`${line.itemId}-${line.sourceKind ?? 'legacy'}-${index}`}>
                                <Typography variant='body2'>
                                    <ItemLabel itemId={line.itemId} names={props.names} /> × {line.quantity.toLocaleString(locale)}
                                    {line.sourceKind && ` — ${kinds.get(line.sourceKind) ?? receipts.unknown}`}
                                </Typography>
                                <WhereToGetIt workspaceId={props.workspaceId} itemId={line.itemId} />
                            </Box>
                        ))}
                    </Box>
                </>
            ) : <Typography variant='body2'>{report.lootCapture ? receipts.none : text.noGains}</Typography>}
            {report.lootCapture?.partial && <Typography variant='body2'>{receipts.partial}</Typography>}
            {report.lootCapture?.unverified && <Typography variant='body2'>{receipts.unverified}</Typography>}
            {report.note && <Typography variant='body2'>{fillTemplate(text.addonNote, { note: report.note })}</Typography>}
            <Box component='details'>
                <Typography component='summary' variant='body2'>{text.observationNotes}</Typography>
                <Typography variant='body2'>{report.observationNotes.join(' ')}</Typography>
            </Box>
            <SessionImportAction {...props} />
        </Box>
    );
};

const SessionImportAction = ({ row, imported, awaitingJournal, busy, onImport }: RowProps) => {
    const { common, addonReview: text } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    if (imported) return <Typography variant='body2' color='text.secondary' role='status'>{text.alreadyImported}</Typography>;
    if (row.report.source !== FarmSessionSource.lootAppraiserReloaded && !row.characterInWorkspace) {
        return <Alert severity='warning'>{text.notInWorkspace}</Alert>;
    }
    if (awaitingJournal) return <Typography role='status' variant='body2'>{text.awaiting}</Typography>;

    return (
        <Button
            variant='outlined'
            size='small'
            sx={{ justifySelf: 'start' }}
            aria-label={fillTemplate(text.importAria, { character: row.report.characterName, ended: formatInstant(row.report.endedAt, common.unknown, locale) })}
            disabled={busy}
            onClick={onImport}
        >
            {text.import}
        </Button>
    );
};
