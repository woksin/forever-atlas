// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLayoutEffect, useRef, useState } from 'react';
import { Alert, Box, Button, FormControl, InputLabel, MenuItem, Select, Stack, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import type { ICommandResult } from '@cratis/arc/commands';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspacesText } from '../../workspacesText';
import { MergeWorkspaceExport } from './Merging/Merging';
import { WorkspaceMergeChoice } from './WorkspaceMergeChoice';

export interface MergeSection {
    section: string;
    new: number;
    identical: number;
    conflicting: number;
    choices: WorkspaceMergeChoice[];
    suggested: WorkspaceMergeChoice;
    alreadyMerged: boolean;
    blocked: boolean;
}

export interface MergePreview {
    sections: MergeSection[];
    warnings: { code: string; count: number }[];
    unknownSections: string[];
    notMergedSections: string[];
}

interface MergeResult {
    sections: { section: string; entries: number; skipped: number }[];
    warnings: { code: string; count: number }[];
    notMergedSections: string[];
}

const serverMessage = (outcome: Pick<ICommandResult, 'isValid' | 'validationResults'>, fallback: string) =>
    (!outcome.isValid && outcome.validationResults.map(result => result.message).filter(Boolean).join(' ')) || fallback;

const choiceKeys: Record<WorkspaceMergeChoice, 'skip' | 'import' | 'addNew' | 'keepCurrent' | 'takeIncoming'> = {
    [WorkspaceMergeChoice.skip]: 'skip',
    [WorkspaceMergeChoice.import]: 'import',
    [WorkspaceMergeChoice.addNew]: 'addNew',
    [WorkspaceMergeChoice.keepCurrent]: 'keepCurrent',
    [WorkspaceMergeChoice.takeIncoming]: 'takeIncoming',
};

/** How many entries a choice records for a section; zero means the choice changes nothing. */
const recorded = (section: MergeSection, choice: WorkspaceMergeChoice) =>
    choice === WorkspaceMergeChoice.skip ? 0
        : section.new + (choice === WorkspaceMergeChoice.import || choice === WorkspaceMergeChoice.takeIncoming ? section.conflicting : 0);

export interface WorkspaceMergeReviewProps {
    workspace: { id: Guid; name: string };
    content: string;
    preview: MergePreview;
    onClose: () => void;
}

/** Review how a file compares to the open workspace, choose per section, then merge (ADR 0161). */
export const WorkspaceMergeReview = ({ workspace, content, preview, onClose }: WorkspaceMergeReviewProps) => {
    const { importing: text } = useTranslation(workspacesText);
    const merging = text.merging;
    const format = useMessageFormat();
    const [command] = MergeWorkspaceExport.use();
    const [choices, setChoices] = useState<Record<string, WorkspaceMergeChoice>>(() =>
        Object.fromEntries(preview.sections.map(section => [section.section, section.suggested])));
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();
    const [result, setResult] = useState<MergeResult>();
    const mounted = useRef(false);

    useLayoutEffect(() => {
        mounted.current = true;
        return () => { mounted.current = false; };
    }, []);

    const sectionNames = text.sections as Record<string, string>;
    const warningTexts = text.warnings as Record<string, string>;
    const sectionName = (code: string) => sectionNames[code] ?? code;
    const warnings = (entries: { code: string; count: number }[]) => entries.map(warning => (
        <Alert key={warning.code} severity='warning'>
            {format.fill(warningTexts[warning.code] ?? warning.code, { count: warning.count })}
        </Alert>
    ));
    const notMerged = (codes: string[] | undefined) => (codes?.length ?? 0) > 0 && (
        <Alert severity='warning'>{format.fill(merging.notMerged, { sections: codes!.map(sectionName).join('; ') })}</Alert>
    );

    const confirm = async () => {
        if (busy) return;
        setBusy(true);
        setError(undefined);
        try {
            command.workspaceId = workspace.id;
            command.content = content;
            command.choices = preview.sections
                .filter(section => choices[section.section] !== WorkspaceMergeChoice.skip)
                .map(section => ({ section: section.section, choice: choices[section.section] }));
            const outcome = await command.execute();
            if (!mounted.current) return;
            if (!outcome.isSuccess || !outcome.response) {
                setError(serverMessage(outcome, merging.failed));
                return;
            }
            setResult(outcome.response as unknown as MergeResult);
        } catch {
            if (mounted.current) setError(merging.failed);
        } finally {
            if (mounted.current) setBusy(false);
        }
    };

    if (result) {
        return (
            <Stack spacing={1} alignItems='flex-start' component='section' aria-label={merging.done}>
                <Alert severity='success' role='status'>{merging.done}</Alert>
                <Box component='ul' sx={{ m: 0, pl: 3 }}>
                    {result.sections.filter(entry => entry.entries > 0).map(entry => (
                        <li key={entry.section}>{format.fill(merging.merged, { section: sectionName(entry.section), count: entry.entries })}</li>
                    ))}
                </Box>
                {result.sections.filter(entry => entry.skipped > 0).map(entry => (
                    <Alert key={entry.section} severity='warning'>
                        {format.fill(merging.skipped, { section: sectionName(entry.section), count: entry.skipped })}
                    </Alert>
                ))}
                {warnings(result.warnings)}
                {notMerged(result.notMergedSections)}
                <Button onClick={onClose}>{text.cancel}</Button>
            </Stack>
        );
    }

    const title = format.fill(merging.previewTitle, { name: workspace.name });
    const anything = preview.sections.some(section => recorded(section, choices[section.section]) > 0);

    return (
        <Stack spacing={1.5} alignItems='flex-start' component='section' aria-label={title}>
            <Typography variant='subtitle1' component='h3'>{title}</Typography>
            <Typography color='text.secondary'>{merging.intro}</Typography>
            {preview.sections.length === 0 && <Typography>{merging.nothingToCompare}</Typography>}
            {preview.sections.map(section => {
                const locked = section.alreadyMerged || section.blocked;
                const choice = choices[section.section];
                return (
                    <Stack key={section.section} spacing={0.5} alignItems='flex-start'>
                        <Typography>{sectionName(section.section)}</Typography>
                        <Typography variant='body2' color='text.secondary'>
                            {format.fill(merging.counts, { added: section.new, identical: section.identical, conflicting: section.conflicting })}
                        </Typography>
                        {section.alreadyMerged && <Typography variant='body2'>{merging.alreadyMerged}</Typography>}
                        {section.blocked && !section.alreadyMerged && <Typography variant='body2'>{merging.blocked}</Typography>}
                        {!locked && (
                            <FormControl size='small' sx={{ minWidth: 280 }}>
                                <InputLabel id={`merge-choice-${section.section}`}>{merging.choiceLabel}</InputLabel>
                                <Select
                                    labelId={`merge-choice-${section.section}`}
                                    label={merging.choiceLabel}
                                    value={choice}
                                    disabled={busy}
                                    onChange={event => setChoices(current => ({ ...current, [section.section]: Number(event.target.value) as WorkspaceMergeChoice }))}
                                >
                                    {section.choices.map(option => (
                                        <MenuItem key={option} value={option}>{merging.choices[choiceKeys[option]]}</MenuItem>
                                    ))}
                                </Select>
                            </FormControl>
                        )}
                        {!locked && choice === WorkspaceMergeChoice.addNew && section.conflicting > 0 && (
                            <Typography variant='body2' color='text.secondary'>{merging.addNewKeepsCurrent}</Typography>
                        )}
                    </Stack>
                );
            })}
            {warnings(preview.warnings)}
            {notMerged(preview.notMergedSections)}
            {preview.unknownSections.length > 0 && (
                <Alert severity='warning'>{format.fill(text.unknownSections, { sections: preview.unknownSections.join(', ') })}</Alert>
            )}
            <Alert severity='info'>{text.notInFile}</Alert>
            {!anything && preview.sections.length > 0 && <Typography color='text.secondary'>{merging.nothingChosen}</Typography>}
            {error && <Alert severity='error' role='alert'>{error}</Alert>}
            <Stack direction='row' spacing={1}>
                <Button variant='contained' onClick={confirm} disabled={busy || !anything}>
                    {busy ? merging.merging : format.fill(merging.confirm, { name: workspace.name })}
                </Button>
                <Button onClick={onClose} disabled={busy}>{text.cancel}</Button>
            </Stack>
        </Stack>
    );
};
