// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { CorrectionAcceptanceReason } from './CorrectionAcceptanceReason';
import { CorrectionAuditAction } from './CorrectionAuditAction';
import { CorrectionEvidenceKind } from './CorrectionEvidenceKind';
import { CorrectionRejectionReason } from './CorrectionRejectionReason';
import { CorrectionStatus } from './CorrectionStatus';
import type { ContentText } from '../contentText';

export const correctionStatusLabels = (labels: ContentText['labels']['correctionStatus']): Record<CorrectionStatus, string> => ({
    [CorrectionStatus.proposed]: labels.proposed,
    [CorrectionStatus.accepted]: labels.accepted,
    [CorrectionStatus.rejected]: labels.rejected,
});

export const evidenceKindLabels = (labels: ContentText['labels']['evidenceKind']): Record<CorrectionEvidenceKind, string> => ({
    [CorrectionEvidenceKind.link]: labels.link,
    [CorrectionEvidenceKind.personalObservation]: labels.personalObservation,
});

export const acceptanceReasonLabels = (labels: ContentText['labels']['acceptanceReason']): Record<CorrectionAcceptanceReason, string> => ({
    [CorrectionAcceptanceReason.confirmedByLink]: labels.confirmedByLink,
    [CorrectionAcceptanceReason.confirmedInGame]: labels.confirmedInGame,
    [CorrectionAcceptanceReason.matchesSeveralSources]: labels.matchesSeveralSources,
});

export const correctionRejectionReasonLabels = (labels: ContentText['labels']['correctionRejectionReason']): Record<CorrectionRejectionReason, string> => ({
    [CorrectionRejectionReason.insufficientEvidence]: labels.insufficientEvidence,
    [CorrectionRejectionReason.contradictedByEvidence]: labels.contradictedByEvidence,
    [CorrectionRejectionReason.duplicate]: labels.duplicate,
    [CorrectionRejectionReason.outOfScope]: labels.outOfScope,
    [CorrectionRejectionReason.other]: labels.other,
});

export const auditActionLabels = (labels: ContentText['labels']['auditAction']): Record<CorrectionAuditAction, string> => ({
    [CorrectionAuditAction.proposed]: labels.proposed,
    [CorrectionAuditAction.accepted]: labels.accepted,
    [CorrectionAuditAction.rejected]: labels.rejected,
});
