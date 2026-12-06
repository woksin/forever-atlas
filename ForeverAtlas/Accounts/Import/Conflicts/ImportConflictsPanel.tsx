// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, Chip, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { CompletenessChip } from '../../../Design/CompletenessChip';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ImportDiffSection } from '../Diff/Diff';
import { importDiffText } from '../Diff/importDiffText';
import { ImportHistory } from '../History/History';
import { ImportConflictsForBatch, ImportMergeReason, type ConflictObservation, type ImportSectionConflict } from './Conflicts';
import { importConflictsText } from './importConflictsText';

const Observation = ({ title, observation, kept }: { title: string; observation: ConflictObservation; kept: boolean }) => {
    const text = useTranslation(importConflictsText);
    const format = useMessageFormat();
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeStyle: 'long' });
    const instant = (value: Date | string) => date.format(new Date(value));
    return (
        <Box sx={{ minWidth: 0, overflowWrap: 'anywhere' }}>
            <Typography fontWeight={700}>{title}</Typography>
            <Typography variant='body2'>{format.fill(text.times, {
                observed: observation.observedAt ? instant(observation.observedAt) : text.unknown,
                exported: observation.exportedAt ? instant(observation.exportedAt) : text.unknown,
                received: instant(observation.receivedAt),
            })}</Typography>
            <Typography variant='body2'>{format.fill(text.provenance, {
                source: observation.exportSource, sectionSource: observation.sectionSource || text.unknown,
                generation: observation.generation?.toLocaleString(format.locale) ?? text.unknown,
            })}</Typography>
            <Stack direction='row' gap={0.5} useFlexGap flexWrap='wrap' sx={{ mt: 0.5 }}>
                <CompletenessChip completeness={observation.completeness} />
                {kept && <Chip size='small' color='primary' label={text.kept} />}
                {observation.futureDated && <Chip size='small' color='warning' label={text.futureDated} />}
                {observation.viaConnector != null && <Chip size='small' label={observation.viaConnector ? text.connector : text.manual} />}
                {observation.exportDevice && <Chip size='small' label={format.fill(text.device, { id: observation.exportDevice })} />}
            </Stack>
        </Box>
    );
};

const Conflict = ({ workspaceId, row }: { workspaceId: Guid; row: ImportSectionConflict }) => {
    const text = useTranslation(importConflictsText);
    const { sections } = useTranslation(importDiffText);
    const format = useMessageFormat();
    const otherSource = (row.keptIncoming ? row.prior : row.incoming).sectionSource;
    const section = sections[ImportDiffSection[row.section] as keyof typeof sections];
    const reason = text.reasons[ImportMergeReason[row.reason] as keyof typeof text.reasons];
    return (
        <Paper component='li' variant='outlined' sx={{ p: 1.5, listStyle: 'none' }}>
            <Stack gap={1}>
                <Typography component='h3' variant='subtitle1' fontWeight={700}>{row.name} · {section}</Typography>
                <Typography variant='body2'>{reason}</Typography>
                <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: 'repeat(2, minmax(0, 1fr))' }, gap: 1.5 }}>
                    <Observation title={text.prior} observation={row.prior} kept={!row.keptIncoming} />
                    <Observation title={text.incoming} observation={row.incoming} kept={row.keptIncoming} />
                </Box>
                {row.canReviewOtherSource
                    ? <>
                        <Typography variant='body2' color='text.secondary'>{text.reviewNote}</Typography>
                        <Button component={RouterLink} to={`/characters/${row.characterId}?workspace=${workspaceId}#section-sources`} size='small' sx={{ alignSelf: 'start' }}>{format.fill(text.review, { source: otherSource ?? text.unknown })}</Button>
                    </>
                    : <Typography variant='body2' color='text.secondary'>{text.noPin}</Typography>}
            </Stack>
        </Paper>
    );
};

const ConflictsForBatch = ({ workspaceId, batchKey }: { workspaceId: Guid; batchKey: string }) => {
    const text = useTranslation(importConflictsText);
    const [result] = ImportConflictsForBatch.use({ workspaceId, batchKey });
    const batch = result.hasData ? result.data : undefined;
    return (
        <Stack gap={1}>
            <Typography variant='body2' color='text.secondary'>{text.evidence}</Typography>
            {batch?.futureDated && <Alert severity='warning'>{text.clockWarning}</Alert>}
            <QueryState isPerforming={result.isPerforming} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                hasData={result.hasData} isEmpty={!batch?.conflicts.length} emptyMessage={batch?.available ? text.empty : text.unavailable}>
                <Stack component='ul' gap={1} sx={{ m: 0, p: 0 }}>
                    {batch?.conflicts.map((row, index) => <Conflict key={`${row.characterId}:${row.section}:${index}`} workspaceId={workspaceId} row={row} />)}
                </Stack>
            </QueryState>
        </Stack>
    );
};

export const ImportConflictsForDiff = ({ workspaceId, batchKey }: { workspaceId: string; batchKey: string }) => {
    const text = useTranslation(importConflictsText);
    const [isOpen, setOpen] = useState(false);
    return (
        <Box component='details' onToggle={event => setOpen(event.currentTarget.open)}>
            <Typography component='summary' sx={{ cursor: 'pointer', fontWeight: 700 }}>{text.title}</Typography>
            {isOpen && <ConflictsForBatch workspaceId={Guid.parse(workspaceId)} batchKey={batchKey} />}
        </Box>
    );
};

const ConflictBatchPicker = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(importConflictsText);
    const format = useMessageFormat();
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeStyle: 'long' });
    const [selectedId, setSelectedId] = useState('');
    const [history] = ImportHistory.use({ workspaceId });
    const batches = (history.data ?? []).filter(batch => !batch.isDemo && batch.workspaceId.toString() === workspaceId.toString())
        .sort((left, right) => +right.importedAt - +left.importedAt);
    const batch = batches.find(row => row.id.toString() === selectedId) ?? batches[0];
    return (
        <Stack gap={1} sx={{ mt: 1 }}>
            <QueryState isPerforming={history.isPerforming} isAuthorized={history.isAuthorized} isSuccess={history.isSuccess}
                hasData={history.hasData} isEmpty={!batch} emptyMessage={text.noBatches}>
                {batch && <>
                    <TextField select size='small' label={text.batch} value={batch.id.toString()} onChange={event => setSelectedId(event.target.value)}
                        sx={{ alignSelf: 'start', maxWidth: '100%' }}>
                        {batches.map(option => <MenuItem key={option.id.toString()} value={option.id.toString()}>
                            {format.fill(text.batchOption, { source: option.sourceName, received: date.format(new Date(option.importedAt)) })}
                        </MenuItem>)}
                    </TextField>
                    <ConflictsForBatch key={batch.id.toString()} workspaceId={workspaceId} batchKey={batch.batchKey} />
                </>}
            </QueryState>
        </Stack>
    );
};

export const ImportConflictsInInbox = () => {
    const text = useTranslation(importConflictsText);
    const { selected } = useSelectedWorkspace();
    const [isOpen, setOpen] = useState(false);
    if (!selected || selected.isDemo) return null;

    return (
        <Box component='details' open={isOpen} onToggle={event => setOpen(event.currentTarget.open)}>
            <Typography component='summary' variant='h6' sx={{ cursor: 'pointer' }}>{text.title}</Typography>
            {isOpen && <ConflictBatchPicker key={selected.id.toString()} workspaceId={selected.id} />}
        </Box>
    );
};
