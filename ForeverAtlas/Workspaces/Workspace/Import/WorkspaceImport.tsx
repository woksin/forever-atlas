// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ChangeEvent, useId, useLayoutEffect, useRef } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Radio } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspacesText } from '../../workspacesText';
import { PreviewWorkspaceImport } from './Previewing/Previewing';
import { ImportWorkspace } from './Importing/Importing';
import { WorkspaceImportState } from './WorkspaceImportState';
import { PreviewWorkspaceMerge } from './MergePreviewing/MergePreviewing';
import { WorkspaceMergeReview } from './WorkspaceMergeReview';
import { maxNameLength, WorkspaceImportViewModel, type ImportMode, type ImportTexts } from './WorkspaceImportViewModel';
import './WorkspaceImport.css';

export interface WorkspaceImportProps {
    /** Called with the new workspace once the import is recorded, to navigate to it. */
    onImported: (workspaceId: string) => void;
    /** The open workspace, which a file can be merged into (ADR 0161). Without one, only a new workspace is offered. */
    workspace?: { id: Guid; name: string };
    /** A local restore point supplies the same portable file, but only restores into a new workspace. */
    restorePoint?: { label: string; load: () => Promise<Blob> };
}

/**
 * Import a workspace export file: choose where it goes and a file, review what it holds, then confirm. A new workspace
 * takes the whole file (ADR 0136); the open workspace takes the sections chosen in the review (ADR 0161).
 */
export const WorkspaceImport = withViewModel<WorkspaceImportViewModel, WorkspaceImportProps>(WorkspaceImportViewModel, ({ viewModel: importer, props: { onImported, workspace, restorePoint } }) => {
    const { importing: text } = useTranslation(workspacesText);
    const format = useMessageFormat();
    const [previewCommand] = PreviewWorkspaceImport.use();
    const [importCommand] = ImportWorkspace.use();
    const [mergePreviewCommand] = PreviewWorkspaceMerge.use();
    const mode: ImportMode = workspace && !restorePoint ? importer.chosenMode : 'new';
    const { review, mergeReview, name, busy, error } = importer;
    const inputId = useId();
    const fileInput = useRef<HTMLInputElement>(null);
    const texts: ImportTexts = {
        unreadable: text.unreadable, tooLarge: text.tooLarge, refused: text.refused, failed: text.failed,
        mergeRefused: text.merging.refused, defaultName: text.defaultName,
    };

    useLayoutEffect(() => {
        importer.attach();
        return () => importer.detach();
    }, [importer]);

    const previewFile = (load: () => Promise<Blob>) => importer.previewFile(load, mode, workspace?.id,
        { preview: previewCommand, mergePreview: mergePreviewCommand, importer: importCommand }, texts);

    const onFile = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.currentTarget.files?.[0];
        event.currentTarget.value = '';
        if (file) void previewFile(() => Promise.resolve(file));
    };

    const confirm = () => importer.confirm(importCommand, texts, onImported);

    const preview = review?.preview;
    const sectionNames = text.sections as Record<string, string>;
    const warningTexts = text.warnings as Record<string, string>;
    const validName = importer.validName;

    return (
        <div className='workspace-import'>
            <p className='workspace-import__muted'>{text.intro}</p>
            {workspace && !restorePoint && (
                <div role='radiogroup' aria-label={text.mode.label} className='workspace-import__choices'>
                    {([['new', text.mode.newWorkspace], ['merge', format.fill(text.mode.thisWorkspace, { name: workspace.name })]] as const).map(([value, label]) => (
                        <Radio key={value} name={inputId} value={value} label={label} checked={mode === value} disabled={busy !== undefined}
                            onChange={() => importer.chooseMode(value)} />
                    ))}
                </div>
            )}
            {restorePoint ? <Button variant='outline' onClick={() => void previewFile(restorePoint.load)} disabled={busy !== undefined}>
                {busy === 'reading' ? text.reading : restorePoint.label}
            </Button> : <div>
                <input ref={fileInput} id={inputId} type='file' accept='.json,application/json' hidden onChange={onFile} />
                <Button variant='outline' onClick={() => fileInput.current?.click()} disabled={busy !== undefined}>
                    {busy === 'reading' ? text.reading : text.choose}
                </Button>
            </div>}
            {error && <div role='alert'><Message severity='error' text={error} live={false} /></div>}
            {mergeReview && workspace && (
                <WorkspaceMergeReview
                    workspace={workspace}
                    content={mergeReview.content}
                    preview={mergeReview.preview}
                    onClose={() => importer.discard()}
                />
            )}
            {preview && (
                <section className='workspace-import__review' aria-label={text.previewTitle}>
                    <h3>{text.previewTitle}</h3>
                    {preview.sections.length === 0
                        ? <p>{text.nothingToRestore}</p>
                        : (
                            <ul className='workspace-import__list'>
                                {preview.sections.map(entry => (
                                    <li key={entry.section}>
                                        {format.fill(entry.skipped > 0 ? text.restoredWithSkipped : text.restored, {
                                            section: sectionNames[entry.section] ?? entry.section,
                                            count: entry.restored,
                                            skipped: entry.skipped,
                                        })}
                                    </li>
                                ))}
                            </ul>
                        )}
                    {preview.warnings.map(warning => (
                        <div key={warning.code} role='alert'><Message severity='warn' live={false}
                            text={format.fill(warningTexts[warning.code] ?? warning.code, { count: warning.count })} /></div>
                    ))}
                    {preview.unknownSections.length > 0 && (
                        <div role='alert'><Message severity='warn' text={format.fill(text.unknownSections, { sections: preview.unknownSections.join(', ') })} live={false} /></div>
                    )}
                    <div role='alert'><Message severity='info' text={text.notInFile} live={false} /></div>
                    {preview.state === WorkspaceImportState.importedThenDeleted && <Message severity='error' text={text.deleted} />}
                    {preview.state === WorkspaceImportState.alreadyImported && <>
                        <div role='alert'><Message severity='info' text={text.alreadyImported} live={false} /></div>
                        <div className='workspace-import__row'>
                            <Button onClick={() => { importer.discard(); onImported(preview.workspaceId.toString()); }}>{text.open}</Button>
                            <Button variant='ghost' onClick={() => importer.discard()}>{text.cancel}</Button>
                        </div>
                    </>}
                    {preview.state === WorkspaceImportState.notImported && <>
                        <LabeledTextInput label={text.nameLabel} value={name} onChange={value => importer.rename(value)} required maxLength={maxNameLength} />
                        <div className='workspace-import__row'>
                            <Button onClick={confirm} disabled={busy !== undefined || !validName}>
                                {busy === 'importing' ? text.importing : text.confirm}
                            </Button>
                            <Button variant='ghost' onClick={() => importer.discard()} disabled={busy !== undefined}>{text.cancel}</Button>
                        </div>
                    </>}
                </section>
            )}
        </div>
    );
});
