// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ChangeEvent, useId, useLayoutEffect, useRef, useState } from 'react';
import { Alert, Box, Button, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import type { ICommandResult } from '@cratis/arc/commands';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspacesText } from '../../workspacesText';
import { PreviewWorkspaceImport } from './Previewing/Previewing';
import { ImportWorkspace } from './Importing/Importing';
import { WorkspaceImportState } from './WorkspaceImportState';

/** The largest file the server accepts; checked here first so a large file is never sent. */
const maxBytes = 16 * 1024 * 1024;
const maxNameLength = 80;

interface Preview {
    workspaceId: { toString(): string };
    state: WorkspaceImportState;
    sections: { section: string; restored: number; skipped: number }[];
    warnings: { code: string; count: number }[];
    unknownSections: string[];
}

type Review = { content: string; preview: Preview };

const serverMessage = (outcome: Pick<ICommandResult, 'isValid' | 'validationResults'>, fallback: string) =>
    (!outcome.isValid && outcome.validationResults.map(result => result.message).filter(Boolean).join(' ')) || fallback;

export interface WorkspaceImportProps {
    /** Called with the new workspace once the import is recorded, to navigate to it. */
    onImported: (workspaceId: string) => void;
}

/** Import a workspace export file into a new workspace: choose a file, review what it holds, then confirm (ADR 0136). */
export const WorkspaceImport = ({ onImported }: WorkspaceImportProps) => {
    const { importing: text } = useTranslation(workspacesText);
    const format = useMessageFormat();
    const [previewCommand] = PreviewWorkspaceImport.use();
    const [importCommand] = ImportWorkspace.use();
    const [review, setReview] = useState<Review>();
    const [name, setName] = useState('');
    const [busy, setBusy] = useState<'reading' | 'importing'>();
    const [error, setError] = useState<string>();
    const inputId = useId();
    const mounted = useRef(false);

    useLayoutEffect(() => {
        mounted.current = true;
        return () => { mounted.current = false; };
    }, []);

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (!file || busy) return;

        setReview(undefined);
        setError(undefined);
        if (file.size > maxBytes) {
            setError(text.tooLarge);
            return;
        }

        let failure = text.unreadable;
        setBusy('reading');
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (!mounted.current) return;
            failure = text.refused;
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (!mounted.current) return;
            if (!outcome.isSuccess || !outcome.response) {
                setError(serverMessage(outcome, failure));
                return;
            }
            setName(text.defaultName);
            setReview({ content, preview: outcome.response as unknown as Preview });
        } catch {
            if (mounted.current) setError(failure);
        } finally {
            if (mounted.current) setBusy(undefined);
        }
    };

    const confirm = async () => {
        if (!review || busy) return;
        setBusy('importing');
        setError(undefined);
        try {
            importCommand.content = review.content;
            importCommand.name = name.trim();
            const outcome = await importCommand.execute();
            if (!mounted.current) return;
            if (!outcome.isSuccess || !outcome.response) {
                setError(serverMessage(outcome, text.failed));
                return;
            }
            setReview(undefined);
            onImported(outcome.response.toString());
        } catch {
            if (mounted.current) setError(text.failed);
        } finally {
            if (mounted.current) setBusy(undefined);
        }
    };

    const preview = review?.preview;
    const sectionNames = text.sections as Record<string, string>;
    const warningTexts = text.warnings as Record<string, string>;
    const validName = name.trim().length > 0 && name.trim().length <= maxNameLength;

    return (
        <Stack spacing={1.5} alignItems='flex-start'>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <Box>
                <input id={inputId} type='file' accept='.json,application/json' hidden onChange={onFile} />
                <Button variant='outlined' component='label' htmlFor={inputId} disabled={busy !== undefined}>
                    {busy === 'reading' ? text.reading : text.choose}
                </Button>
            </Box>
            {error && <Alert severity='error' role='alert'>{error}</Alert>}
            {preview && (
                <Stack spacing={1} alignItems='flex-start' component='section' aria-label={text.previewTitle}>
                    <Typography variant='subtitle1' component='h3'>{text.previewTitle}</Typography>
                    {preview.sections.length === 0
                        ? <Typography>{text.nothingToRestore}</Typography>
                        : (
                            <Box component='ul' sx={{ m: 0, pl: 3 }}>
                                {preview.sections.map(entry => (
                                    <li key={entry.section}>
                                        {format.fill(entry.skipped > 0 ? text.restoredWithSkipped : text.restored, {
                                            section: sectionNames[entry.section] ?? entry.section,
                                            count: entry.restored,
                                            skipped: entry.skipped,
                                        })}
                                    </li>
                                ))}
                            </Box>
                        )}
                    {preview.warnings.map(warning => (
                        <Alert key={warning.code} severity='warning'>
                            {format.fill(warningTexts[warning.code] ?? warning.code, { count: warning.count })}
                        </Alert>
                    ))}
                    {preview.unknownSections.length > 0 && (
                        <Alert severity='warning'>{format.fill(text.unknownSections, { sections: preview.unknownSections.join(', ') })}</Alert>
                    )}
                    <Alert severity='info'>{text.notInFile}</Alert>
                    {preview.state === WorkspaceImportState.importedThenDeleted && <Alert severity='error'>{text.deleted}</Alert>}
                    {preview.state === WorkspaceImportState.alreadyImported && <>
                        <Alert severity='info'>{text.alreadyImported}</Alert>
                        <Stack direction='row' spacing={1}>
                            <Button variant='contained' onClick={() => { setReview(undefined); onImported(preview.workspaceId.toString()); }}>{text.open}</Button>
                            <Button onClick={() => setReview(undefined)}>{text.cancel}</Button>
                        </Stack>
                    </>}
                    {preview.state === WorkspaceImportState.notImported && <>
                        <TextField
                            label={text.nameLabel}
                            value={name}
                            onChange={event => setName(event.target.value)}
                            size='small'
                            required
                            slotProps={{ htmlInput: { maxLength: maxNameLength } }}
                        />
                        <Stack direction='row' spacing={1}>
                            <Button variant='contained' onClick={confirm} disabled={busy !== undefined || !validName}>
                                {busy === 'importing' ? text.importing : text.confirm}
                            </Button>
                            <Button onClick={() => setReview(undefined)} disabled={busy !== undefined}>{text.cancel}</Button>
                        </Stack>
                    </>}
                </Stack>
            )}
        </Stack>
    );
};
