// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { CommandForm, type CommandFormHandle } from '@cratis/arc.react/commands';
import { observer, withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Surface } from '@cratis/components/Common';
import { DropdownField } from '@cratis/components/CommandForm';
import { Message, ProgressSpinner, Tag } from '@cratis/components/Display';
import { designText } from '../../../Design/designText';
import { QueryFailure } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { contentText } from '../../contentText';
import { formatInstant } from '../../labels';
import { AcceptKnowledgeCorrection } from '../Accepting/Accepting';
import { RejectKnowledgeCorrection } from '../Rejecting/Rejecting';
import { CorrectionAcceptanceReason } from '../CorrectionAcceptanceReason';
import { CorrectionEvidenceKind } from '../CorrectionEvidenceKind';
import { CorrectionRejectionReason } from '../CorrectionRejectionReason';
import { CorrectionStatus } from '../CorrectionStatus';
import { acceptanceReasonLabels, auditActionLabels, correctionRejectionReasonLabels, correctionStatusLabels, evidenceKindLabels } from '../labels';
import { CorrectionsInWorkspace, type KnowledgeCorrection } from './KnowledgeCorrections';
import { CorrectionReviewQueueViewModel } from './CorrectionReviewQueueViewModel';
import './CorrectionReviewQueue.css';

const reviewer = 'Local reviewer';

const correctionKey = (correction: KnowledgeCorrection) => `${correction.workspaceId}:${correction.id}`;
const reasonOptions = (labels: Record<number, string>) => Object.entries(labels).map(([value, label]) => ({ value: Number(value), label }));

interface CorrectionCardProps {
    correction: KnowledgeCorrection;
    viewModel: CorrectionReviewQueueViewModel;
}

const ReviewForm = observer(({ correction, viewModel }: CorrectionCardProps) => {
    const { labels, corrections: text } = useTranslation(contentText);
    const acceptForm = useRef<CommandFormHandle>(null);
    const rejectForm = useRef<CommandFormHandle>(null);
    const [error, setError] = useState<string>();
    const key = correctionKey(correction);
    const locked = viewModel.isLocked(key);
    const reviewMetadata = { workspaceId: correction.workspaceId, correctionId: correction.id, reviewer };

    // Both action buttons submit through the same row lock, but each owns a different command form.
    const submit = async (form: CommandFormHandle | null, fallback: string) => {
        if (!form) return;
        const outcome = await viewModel.submit(key, form, fallback);
        if (outcome) setError(outcome.message);
    };

    return (
        <div className='correction-review__actions'>
            <div className='correction-review__action'>
                <CommandForm command={AcceptKnowledgeCorrection} formRef={acceptForm} showErrors={false}
                    initialValues={{ ...reviewMetadata, reason: CorrectionAcceptanceReason.confirmedByLink }}>
                    <DropdownField<AcceptKnowledgeCorrection> title={text.acceptanceReason} value={command => command.reason} required
                        options={reasonOptions(acceptanceReasonLabels(labels.acceptanceReason))} optionValue='value' optionLabel='label' />
                </CommandForm>
                <Button type='button' className='correction-review__button' aria-disabled={locked}
                    label={text.accept} onClick={() => void submit(acceptForm.current, text.acceptFailed)} />
            </div>
            <div className='correction-review__action'>
                <CommandForm command={RejectKnowledgeCorrection} formRef={rejectForm} showErrors={false}
                    initialValues={{ ...reviewMetadata, reason: CorrectionRejectionReason.insufficientEvidence }}>
                    <DropdownField<RejectKnowledgeCorrection> title={text.rejectionReason} value={command => command.reason} required
                        options={reasonOptions(correctionRejectionReasonLabels(labels.correctionRejectionReason))} optionValue='value' optionLabel='label' />
                </CommandForm>
                <Button type='button' className='correction-review__button' variant='outline' tone='critical' aria-disabled={locked}
                    label={text.reject} onClick={() => void submit(rejectForm.current, text.rejectFailed)} />
            </div>
            {error && <Message severity='error' text={error} />}
        </div>
    );
});

const isWebLink = (value: string) => /^https?:\/\//i.test(value);

const CorrectionCard = ({ correction, viewModel }: CorrectionCardProps) => {
    const { common, labels, corrections: text } = useTranslation(contentText);
    const titleId = useId();
    const evidenceKinds = evidenceKindLabels(labels.evidenceKind);
    const auditActions = auditActionLabels(labels.auditAction);
    return (
        <Surface as='article' aria-labelledby={titleId} className='correction-review__card'>
            <div className='correction-review__summary'>
                <Tag severity={correction.status === CorrectionStatus.accepted ? 'success' : correction.status === CorrectionStatus.rejected ? 'danger' : 'secondary'}
                    value={correctionStatusLabels(labels.correctionStatus)[correction.status]} />
                <h3 id={titleId} className='correction-review__title'>{correction.target.key} · {correction.fieldKey}</h3>
            </div>
            <p className='correction-review__value'>{fillTemplate(text.original, { value: correction.originalValue ?? text.notCarried })}</p>
            <p className='correction-review__value'>
                {correction.status === CorrectionStatus.accepted ? text.override : text.proposed}<strong>{correction.proposedValue}</strong>
                {correction.status === CorrectionStatus.accepted && fillTemplate(text.acceptedBy, { reviewer: String(correction.reviewer), date: formatInstant(correction.reviewedAt, common.unknown) })}
            </p>
            <ul className='correction-review__entries'>
                {correction.evidence.map((item, index) => (
                    <li key={index}>
                        {evidenceKinds[item.kind]}:{' '}
                        {item.kind === CorrectionEvidenceKind.link && isWebLink(item.value)
                            ? <a className='correction-review__link' href={item.value} target='_blank' rel='noopener noreferrer'>{item.value}</a>
                            : item.value}
                    </li>
                ))}
            </ul>
            <p className='correction-review__audit-label'>{text.audit}</p>
            <ul className='correction-review__entries'>
                {correction.audit.map((entry, index) => (
                    <li key={index}>{formatInstant(entry.at, common.unknown)} · {entry.by} · {auditActions[entry.action]}{entry.note ? fillTemplate(text.auditNote, { note: entry.note }) : ''}</li>
                ))}
            </ul>
            {correction.status === CorrectionStatus.proposed && <ReviewForm correction={correction} viewModel={viewModel} />}
        </Surface>
    );
};

const CorrectionResults = ({ viewModel }: { viewModel: CorrectionReviewQueueViewModel }) => {
    const { corrections: text } = useTranslation(contentText);
    const { query } = useTranslation(designText);
    const { selected } = useSelectedWorkspace();
    const [corrections] = CorrectionsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const { data, hasData, isAuthorized, isPerforming, isSuccess } = corrections;

    if (!isAuthorized) return <div role='alert'><Message severity='warn' text={query.unauthorized} live={false} /></div>;
    if (!isPerforming && !isSuccess) return <QueryFailure />;
    if (isPerforming && !hasData) return <ProgressSpinner className='correction-review__loading' aria-label={query.loading} />;
    if (!hasData) return <p className='correction-review__empty' role='status'>{text.empty}</p>;

    const sorted = [...data].sort((a, b) =>
        Number(a.status !== CorrectionStatus.proposed) - Number(b.status !== CorrectionStatus.proposed) ||
        new Date(b.proposedAt).getTime() - new Date(a.proposedAt).getTime());
    return <>{sorted.map(correction => <CorrectionCard key={correctionKey(correction)} correction={correction} viewModel={viewModel} />)}</>;
};

/** Review queue and audit of knowledge corrections in the selected workspace. Nothing is accepted automatically. */
export const CorrectionReviewQueue = withViewModel(CorrectionReviewQueueViewModel, ({ viewModel }) => {
    const { corrections: text } = useTranslation(contentText);
    return (
        <div className='correction-review'>
            <div role='alert'><Message severity='info' text={text.queueNotice} live={false} /></div>
            <CorrectionResults viewModel={viewModel} />
        </div>
    );
});
