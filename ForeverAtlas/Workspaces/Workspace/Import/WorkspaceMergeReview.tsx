// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLayoutEffect } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspacesText } from '../../workspacesText';
import { MergeWorkspaceExport } from './Merging/Merging';
import { PreviewWorkspaceMerge } from './MergePreviewing/MergePreviewing';
import { WorkspaceMergeChoice } from './WorkspaceMergeChoice';
import { WorkspaceMergeReviewViewModel, type MergePreview } from './WorkspaceMergeReviewViewModel';
import './WorkspaceImport.css';

export type { MergePreview, MergeSection } from './WorkspaceMergeReviewViewModel';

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
export const WorkspaceMergeReview = withViewModel<WorkspaceMergeReviewViewModel, WorkspaceMergeReviewProps>(WorkspaceMergeReviewViewModel, ({ viewModel: review, props: { workspace, content, preview: first, onClose } }) => {
    const { importing: text } = useTranslation(workspacesText);
    const merging = text.merging;
    const format = useMessageFormat();
    const [command] = MergeWorkspaceExport.use();
    const [previewCommand] = PreviewWorkspaceMerge.use();
    const accepted = review.acceptedFor(first);
    const preview = accepted.preview;
    // The choices shown. They differ from the accepted ones only while a preview for them is on its way.
    const choices = review.choicesFor(first);
    const { refreshing, busy, error, result } = review;

    useLayoutEffect(() => {
        review.attach();
        return () => review.detach();
    }, [review]);

    const sectionNames = text.sections as Record<string, string>;
    const warningTexts = text.warnings as Record<string, string>;
    const sectionName = (code: string) => sectionNames[code] ?? code;
    const warnings = (entries: { code: string; count: number }[]) => entries.map(warning => (
        <div key={warning.code} role='alert'><Message severity='warn' live={false}
            text={format.fill(warningTexts[warning.code] ?? warning.code, { count: warning.count })} /></div>
    ));
    const notMerged = (codes: string[] | undefined) => (codes?.length ?? 0) > 0 && (
        <div role='alert'><Message severity='warn' text={format.fill(merging.notMerged, { sections: codes!.map(sectionName).join('; ') })} live={false} /></div>
    );

    const choose = (section: string, choice: WorkspaceMergeChoice) =>
        review.choose(first, section, choice, workspace.id, content, previewCommand, merging);
    const confirm = () => review.confirm(first, workspace.id, content, command, merging);

    if (result) {
        return (
            <section className='workspace-import__review' aria-label={merging.done}>
                <div role='status'><Message severity='success' text={merging.done} live={false} /></div>
                <ul className='workspace-import__list'>
                    {result.sections.filter(entry => entry.entries > 0).map(entry => (
                        <li key={entry.section}>{format.fill(merging.merged, { section: sectionName(entry.section), count: entry.entries })}</li>
                    ))}
                </ul>
                {result.sections.filter(entry => entry.skipped > 0).map(entry => (
                    <div key={entry.section} role='alert'><Message severity='warn' live={false}
                        text={format.fill(merging.skipped, { section: sectionName(entry.section), count: entry.skipped })} /></div>
                ))}
                {warnings(result.warnings)}
                {notMerged(result.notMergedSections)}
                <Button variant='ghost' onClick={onClose}>{text.cancel}</Button>
            </section>
        );
    }

    const title = format.fill(merging.previewTitle, { name: workspace.name });
    // Counts for choices that are still being previewed are not shown as settled, and the merge waits for them.
    const anything = preview.sections.some(section => accepted.choices[section.section] !== WorkspaceMergeChoice.skip && section.writes > 0);
    const ready = !preview.refusal && review.canConfirm(first);

    return (
        <section className='workspace-import__review' aria-label={title}>
            <h3>{title}</h3>
            <p className='workspace-import__muted'>{merging.intro}</p>
            {preview.sections.length === 0 && <p>{merging.nothingToCompare}</p>}
            {preview.sections.map(section => {
                const locked = section.alreadyMerged || section.blocked;
                const choice = choices[section.section];
                return (
                    <div key={section.section} className='workspace-import__section'>
                        <p>{sectionName(section.section)}</p>
                        <p className='workspace-import__muted'>
                            {format.fill(merging.counts, { added: section.new, identical: section.identical, conflicting: section.conflicting })}
                        </p>
                        {section.alreadyMerged && <p>{merging.alreadyMerged}</p>}
                        {section.blocked && !section.alreadyMerged && <p>{merging.blocked}</p>}
                        {section.overLimit && !locked && (
                            <p>{format.fill(merging.overLimit, { limit: section.limit ?? 0 })}</p>
                        )}
                        {!locked && !refreshing && choice !== WorkspaceMergeChoice.skip && (
                            <p className='workspace-import__muted'>
                                {format.fill(merging.records, { count: section.writes, leftOut: section.leftOut })}
                            </p>
                        )}
                        {!locked && (
                            <LabeledDropdown<number> label={merging.choiceLabel} width='280px' value={choice}
                                disabled={busy || refreshing || section.overLimit}
                                onChange={next => { void choose(section.section, next as WorkspaceMergeChoice); }}
                                options={section.choices.map(option => ({
                                    value: option,
                                    label: section.section === 'apiCapabilities' && option === WorkspaceMergeChoice.import
                                        ? merging.choices.combineProbe : merging.choices[choiceKeys[option]],
                                }))} />
                        )}
                        {!locked && choice === WorkspaceMergeChoice.addNew && section.conflicting > 0 && (
                            <p className='workspace-import__muted'>{merging.addNewKeepsCurrent}</p>
                        )}
                    </div>
                );
            })}
            {warnings(preview.warnings)}
            {notMerged(preview.notMergedSections)}
            {preview.unknownSections.length > 0 && (
                <div role='alert'><Message severity='warn' text={format.fill(text.unknownSections, { sections: preview.unknownSections.join(', ') })} live={false} /></div>
            )}
            <div role='alert'><Message severity='info' text={text.notInFile} live={false} /></div>
            {preview.refusal && <div role='alert'><Message severity='error' text={preview.refusal} live={false} /></div>}
            {!anything && !refreshing && preview.sections.length > 0 && <p className='workspace-import__muted'>{merging.nothingChosen}</p>}
            {error && <div role='alert'><Message severity='error' text={error} live={false} /></div>}
            <div className='workspace-import__row'>
                <Button onClick={confirm} disabled={busy || !anything || !ready}>
                    {busy ? merging.merging : format.fill(merging.confirm, { name: workspace.name })}
                </Button>
                <Button variant='ghost' onClick={onClose} disabled={busy}>{text.cancel}</Button>
            </div>
        </section>
    );
});
