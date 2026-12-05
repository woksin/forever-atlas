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
import { PreviewWorkspaceMerge } from './MergePreviewing/MergePreviewing';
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
    /** Entries the merge would record for the previewed choices, as the server plans them. */
    writes: number;
    leftOut: number;
    overLimit: boolean;
    limit?: number | null;
}

export interface MergePreview {
    sections: MergeSection[];
    warnings: { code: string; count: number }[];
    unknownSections: string[];
    notMergedSections: string[];
    refusal?: string | null;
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

export interface WorkspaceMergeReviewProps {
    workspace: { id: Guid; name: string };
    content: string;
    preview: MergePreview;
    onClose: () => void;
}

/** Review how a file compares to the open workspace, choose per section, then merge (ADR 0161). */
export const WorkspaceMergeReview = ({ workspace, content, preview: first, onClose }: WorkspaceMergeReviewProps) => {
    const { importing: text } = useTranslation(workspacesText);
    const merging = text.merging;
    const format = useMessageFormat();
    const [command] = MergeWorkspaceExport.use();
    const [previewCommand] = PreviewWorkspaceMerge.use();
    // The preview for the choices shown. It is asked for again when a choice changes, so what each section says it
    // records is what the merge plans for exactly these choices.
    const [preview, setPreview] = useState(first);
    const [choices, setChoices] = useState<Record<string, WorkspaceMergeChoice>>(() =>
        Object.fromEntries(first.sections.map(section => [section.section, section.suggested])));
    const [refreshing, setRefreshing] = useState(false);
    const asked = useRef(0);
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

    const choose = async (section: string, choice: WorkspaceMergeChoice) => {
        const next = { ...choices, [section]: choice };
        const request = ++asked.current;
        setChoices(next);
        setRefreshing(true);
        setError(undefined);
        try {
            previewCommand.workspaceId = workspace.id;
            previewCommand.content = content;
            previewCommand.choices = Object.entries(next).map(([code, chosen]) => ({ section: code, choice: chosen }));
            const outcome = await previewCommand.execute();
            if (!mounted.current || request !== asked.current) return;
            if (!outcome.isSuccess || !outcome.response) {
                // The preview shown still describes the earlier choices, so those stand.
                setChoices(choices);
                setError(serverMessage(outcome, merging.refused));
                return;
            }
            const compared = outcome.response as unknown as MergePreview;
            setPreview(compared);
            // A choice the section no longer offers (it is over its limit) falls back to skip.
            setChoices(current => Object.fromEntries(compared.sections.map(entry =>
                [entry.section, entry.choices.includes(current[entry.section]) ? current[entry.section] : WorkspaceMergeChoice.skip])));
        } catch {
            if (mounted.current && request === asked.current) {
                setChoices(choices);
                setError(merging.refused);
            }
        } finally {
            if (mounted.current && request === asked.current) setRefreshing(false);
        }
    };

    const confirm = async () => {
        if (busy || refreshing) return;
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
    // Counts for choices that are still being previewed are not shown as settled, and the merge waits for them.
    const anything = preview.sections.some(section => choices[section.section] !== WorkspaceMergeChoice.skip && section.writes > 0);
    const ready = !refreshing && !preview.refusal;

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
                        {section.overLimit && !locked && (
                            <Typography variant='body2'>{format.fill(merging.overLimit, { limit: section.limit ?? 0 })}</Typography>
                        )}
                        {!locked && !refreshing && choice !== WorkspaceMergeChoice.skip && (
                            <Typography variant='body2' color='text.secondary'>
                                {format.fill(merging.records, { count: section.writes, leftOut: section.leftOut })}
                            </Typography>
                        )}
                        {!locked && (
                            <FormControl size='small' sx={{ minWidth: 280 }}>
                                <InputLabel id={`merge-choice-${section.section}`}>{merging.choiceLabel}</InputLabel>
                                <Select
                                    labelId={`merge-choice-${section.section}`}
                                    label={merging.choiceLabel}
                                    value={choice}
                                    disabled={busy || section.overLimit}
                                    onChange={event => { void choose(section.section, Number(event.target.value) as WorkspaceMergeChoice); }}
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
            {preview.refusal && <Alert severity='error' role='alert'>{preview.refusal}</Alert>}
            {!anything && !refreshing && preview.sections.length > 0 && <Typography color='text.secondary'>{merging.nothingChosen}</Typography>}
            {error && <Alert severity='error' role='alert'>{error}</Alert>}
            <Stack direction='row' spacing={1}>
                <Button variant='contained' onClick={confirm} disabled={busy || !anything || !ready}>
                    {busy ? merging.merging : format.fill(merging.confirm, { name: workspace.name })}
                </Button>
                <Button onClick={onClose} disabled={busy}>{text.cancel}</Button>
            </Stack>
        </Stack>
    );
};
