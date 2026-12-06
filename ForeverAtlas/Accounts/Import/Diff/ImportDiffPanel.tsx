// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Button, Chip, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { formatCopper } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { dataQualityPath } from '../../../Settings/DataQuality/DataQualityContext';
import { ImportConflictsForDiff } from '../Conflicts/ImportConflictsPanel';
import type { ImportBatch } from '../History/History';
import { ImportDiffForBatch, ImportDiffSection, ImportDiffState, type ImportDiffCharacterGroup, type ImportSectionDiff } from './Diff';
import { importDiffText } from './importDiffText';

const SectionChange = ({ section }: { section: ImportSectionDiff }) => {
    const text = useTranslation(importDiffText);
    const format = useMessageFormat();
    const amount = (value?: number) => value == null ? '' : section.section === ImportDiffSection.gold
        ? formatCopper(value, format.locale)
        : value.toLocaleString(format.locale);
    const values = { previous: amount(section.previous), current: amount(section.current) };
    const message = {
        [ImportDiffState.changed]: section.previous === section.current ? text.sameCount : text.changed,
        [ImportDiffState.unchanged]: text.unchanged,
        [ImportDiffState.noBaseline]: text.first,
        [ImportDiffState.notObserved]: text.missing,
        [ImportDiffState.limitedEvidence]: text.limited,
        [ImportDiffState.reportedChange]: section.previous === section.current ? text.reportedSameCount : text.reportedChange,
    }[section.state];
    return <li>{format.fill(text.label, {
        section: text.sections[ImportDiffSection[section.section] as keyof typeof text.sections],
        value: format.fill(message, values),
    })}</li>;
};

const CharacterChanges = ({ group }: { group: ImportDiffCharacterGroup }) => {
    const text = useTranslation(importDiffText);
    const format = useMessageFormat();
    const changed = group.observations.reduce((count, character) => count + character.sections.filter(section =>
        section.state === ImportDiffState.changed || section.state === ImportDiffState.reportedChange).length, 0);
    const summary = changed > 0
        ? format.fill(changed === 1 ? text.characterChangedOne : text.characterChanged, { name: group.name, count: changed })
        : group.name;
    return (
        <Box component='details'>
            <Typography component='summary' sx={{ cursor: 'pointer', fontWeight: 700 }}>{summary}</Typography>
            {group.observations.map(character => (
                <Box key={character.id.toString()} sx={{ pl: 2 }}>
                    {character.id.toString() !== group.id.toString() && <Typography variant='subtitle2'>
                        {format.fill(text.alias, { name: character.name })}
                    </Typography>}
                    {character.observedInCurrent
                        ? <Box component='ul' sx={{ my: 0, pl: 3 }}>
                            {character.sections.map(section => <SectionChange key={section.section} section={section} />)}
                        </Box>
                        : <Typography variant='body2'>{format.fill(text.notObservedCharacter, { name: character.name })}</Typography>}
                </Box>
            ))}
        </Box>
    );
};

export const ImportDiffPanel = ({ workspaceId, batchKey, isDemo, warnings = [] }: {
    workspaceId: string; batchKey: string; isDemo?: boolean; warnings?: readonly string[];
}) => {
    const text = useTranslation(importDiffText);
    const format = useMessageFormat();
    const [result] = ImportDiffForBatch.use({ workspaceId: Guid.parse(workspaceId), batchKey });
    const diff = result.hasData ? result.data : undefined;

    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                <Typography variant='h6' component='h2'>{text.title}</Typography>
                {isDemo && <Chip size='small' color='warning' label={text.demo} />}
            </Box>
            {warnings.length > 0 && <Box>
                <Typography variant='subtitle2'>{text.reviewNotes}</Typography>
                <Box component='ul' sx={{ my: 0, pl: 3 }}>{warnings.map(warning => <li key={warning}>{warning}</li>)}</Box>
            </Box>}
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
                isSuccess={result.isSuccess} isEmpty={!diff?.characters.length} emptyMessage={text.noCharacters}>
                {diff && <>
                    <Typography variant='body2' color='text.secondary'>
                        {diff.previousImportedAt == null ? text.noBaseline : format.fill(text.comparedWith, { time: format.instant(diff.previousImportedAt) })}
                    </Typography>
                    <Typography variant='body2' color='text.secondary'>{text.evidence}</Typography>
                    {diff.characters.map(group => <CharacterChanges key={group.id.toString()} group={group} />)}
                </>}
            </QueryState>
            {!isDemo && <ImportConflictsForDiff key={`${workspaceId}:${batchKey}`} workspaceId={workspaceId} batchKey={batchKey} />}
            <Button component={RouterLink} to={dataQualityPath} size='small' sx={{ alignSelf: 'start' }}>{text.dataQuality}</Button>
        </Box>
    );
};

// The separately mapped inventory adapters do not record account character snapshots.
const inventoryOnlySources = new Set(['bagsync', 'syndicator', 'datastore']);

export const CoverageImportDiff = ({ workspaceId, batches }: { workspaceId: string; batches: readonly ImportBatch[] }) => {
    const text = useTranslation(importDiffText);
    const format = useMessageFormat();
    const [selectedId, setSelectedId] = useState<string>('');
    const options = batches.filter(batch => !inventoryOnlySources.has(batch.sourceName)).sort((left, right) => +right.importedAt - +left.importedAt);
    const selected = options.find(batch => batch.id.toString() === selectedId) ?? options[0];
    if (!selected) return null;

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <TextField select size='small' label={text.batch} value={selected.id.toString()} onChange={event => setSelectedId(event.target.value)}
                sx={{ alignSelf: 'start', maxWidth: '100%' }}>
                {options.map(batch => <MenuItem key={batch.id.toString()} value={batch.id.toString()}>
                    {format.fill(text.batchOption, { source: batch.sourceName, time: format.instant(batch.importedAt) })}
                </MenuItem>)}
            </TextField>
            <ImportDiffPanel key={selected.id.toString()} workspaceId={workspaceId} batchKey={selected.batchKey} isDemo={selected.isDemo} />
        </Box>
    );
};
