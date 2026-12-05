// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { Alert, Box, Button, Chip, Link, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AcceptKnowledgeCorrection } from '../Accepting/Accepting';
import { CorrectionsInWorkspace, KnowledgeCorrection } from './KnowledgeCorrections';
import { RejectKnowledgeCorrection } from '../Rejecting/Rejecting';
import { CorrectionAcceptanceReason } from '../CorrectionAcceptanceReason';
import { CorrectionEvidenceKind } from '../CorrectionEvidenceKind';
import { CorrectionRejectionReason } from '../CorrectionRejectionReason';
import { CorrectionStatus } from '../CorrectionStatus';
import { acceptanceReasonLabels, auditActionLabels, correctionRejectionReasonLabels, correctionStatusLabels, evidenceKindLabels } from '../labels';
import { formatInstant } from '../../labels';
import { runCommand } from '../../runCommand';
import { contentText } from '../../contentText';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { panelPadding, stackedFormSx } from '../../../Design/responsive';

const reviewer = 'Local reviewer';

const ReviewForm = ({ workspaceId, correctionId }: { workspaceId: string; correctionId: string }) => {
    const { labels, corrections: text } = useTranslation(contentText);
    const [accept] = AcceptKnowledgeCorrection.use();
    const [reject] = RejectKnowledgeCorrection.use();
    const [acceptReason, setAcceptReason] = useState<CorrectionAcceptanceReason>(CorrectionAcceptanceReason.confirmedByLink);
    const [rejectReason, setRejectReason] = useState<CorrectionRejectionReason>(CorrectionRejectionReason.insufficientEvidence);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();

    const run = async (event: FormEvent, accepting: boolean) => {
        event.preventDefault();
        setBusy(true);
        const command = accepting ? accept : reject;
        command.workspaceId = Guid.parse(workspaceId) as never;
        command.correctionId = Guid.parse(correctionId) as never;
        command.reviewer = reviewer;
        if (accepting) accept.reason = acceptReason; else reject.reason = rejectReason;
        setError(await runCommand(command, accepting ? text.acceptFailed : text.rejectFailed));
        setBusy(false);
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box component='form' onSubmit={e => run(e, true)} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap', ...stackedFormSx }}>
                <TextField select size='small' label={text.acceptanceReason} value={acceptReason} onChange={e => setAcceptReason(Number(e.target.value))} sx={{ minWidth: { sm: 260 } }}>
                    {(Object.entries(acceptanceReasonLabels(labels.acceptanceReason)) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
                </TextField>
                <Button type='submit' variant='contained' disabled={busy}>{text.accept}</Button>
            </Box>
            <Box component='form' onSubmit={e => run(e, false)} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap', ...stackedFormSx }}>
                <TextField select size='small' label={text.rejectionReason} value={rejectReason} onChange={e => setRejectReason(Number(e.target.value))} sx={{ minWidth: { sm: 260 } }}>
                    {(Object.entries(correctionRejectionReasonLabels(labels.correctionRejectionReason)) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
                </TextField>
                <Button type='submit' variant='outlined' color='error' disabled={busy}>{text.reject}</Button>
            </Box>
            {error && <Alert severity='error'>{error}</Alert>}
        </Box>
    );
};

const isWebLink = (value: string) => /^https?:\/\//i.test(value);

const CorrectionCard = ({ correction }: { correction: KnowledgeCorrection }) => {
    const { common, labels, corrections: text } = useTranslation(contentText);
    const evidenceKinds = evidenceKindLabels(labels.evidenceKind);
    return (
    <Paper variant='outlined' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
            <Chip size='small' color={correction.status === CorrectionStatus.accepted ? 'success' : correction.status === CorrectionStatus.rejected ? 'error' : 'default'} label={correctionStatusLabels(labels.correctionStatus)[correction.status]} />
            <Typography variant='subtitle1' component='h3'>{correction.target.key} · {correction.fieldKey}</Typography>
        </Box>
        <Typography variant='body2'>{fillTemplate(text.original, { value: correction.originalValue ?? text.notCarried })}</Typography>
        <Typography variant='body2'>
            {correction.status === CorrectionStatus.accepted ? text.override : text.proposed}<strong>{correction.proposedValue}</strong>
            {correction.status === CorrectionStatus.accepted && fillTemplate(text.acceptedBy, { reviewer: correction.reviewer, date: formatInstant(correction.reviewedAt, common.unknown) })}
        </Typography>
        <Box component='ul' sx={{ m: 0, pl: 3 }}>
            {correction.evidence.map((item, index) => (
                <li key={index}>
                    {evidenceKinds[item.kind]}:{' '}
                    {item.kind === CorrectionEvidenceKind.link && isWebLink(item.value)
                        ? <Link href={item.value} target='_blank' rel='noopener noreferrer'>{item.value}</Link>
                        : item.value}
                </li>
            ))}
        </Box>
        <Typography variant='caption' color='text.secondary'>{text.audit}</Typography>
        <Box component='ul' sx={{ m: 0, pl: 3 }}>
            {correction.audit.map((entry, index) => (
                <li key={index}>{formatInstant(entry.at, common.unknown)} · {entry.by} · {auditActionLabels(labels.auditAction)[entry.action]}{entry.note ? fillTemplate(text.auditNote, { note: entry.note }) : ''}</li>
            ))}
        </Box>
        {correction.status === CorrectionStatus.proposed && <ReviewForm workspaceId={correction.workspaceId.toString()} correctionId={correction.id.toString()} />}
    </Paper>
    );
};

/** Review queue and audit of knowledge corrections in the selected workspace. Nothing is accepted automatically. */
export const CorrectionReviewQueue = () => {
    const { corrections: text } = useTranslation(contentText);
    const { selected } = useSelectedWorkspace();
    const [corrections] = CorrectionsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const sorted = [...corrections.data].sort((a, b) =>
        Number(a.status !== CorrectionStatus.proposed) - Number(b.status !== CorrectionStatus.proposed) ||
        new Date(b.proposedAt).getTime() - new Date(a.proposedAt).getTime());

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Alert severity='info'>{text.queueNotice}</Alert>
            <QueryState isPerforming={corrections.isPerforming} hasData={corrections.hasData} isAuthorized={corrections.isAuthorized} isSuccess={corrections.isSuccess} isEmpty={sorted.length === 0} emptyMessage={text.empty}>
                {sorted.map(correction => <CorrectionCard key={correction.id.toString()} correction={correction} />)}
            </QueryState>
        </Box>
    );
};
