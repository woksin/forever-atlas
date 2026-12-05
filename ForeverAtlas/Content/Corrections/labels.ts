// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { CorrectionAcceptanceReason } from './CorrectionAcceptanceReason';
import { CorrectionAuditAction } from './CorrectionAuditAction';
import { CorrectionEvidenceKind } from './CorrectionEvidenceKind';
import { CorrectionRejectionReason } from './CorrectionRejectionReason';
import { CorrectionStatus } from './CorrectionStatus';

export const correctionStatusLabels: Record<CorrectionStatus, string> = {
    [CorrectionStatus.proposed]: 'Proposed',
    [CorrectionStatus.accepted]: 'Accepted',
    [CorrectionStatus.rejected]: 'Rejected',
};

export const evidenceKindLabels: Record<CorrectionEvidenceKind, string> = {
    [CorrectionEvidenceKind.link]: 'Link',
    [CorrectionEvidenceKind.personalObservation]: 'Personal observation',
};

export const acceptanceReasonLabels: Record<CorrectionAcceptanceReason, string> = {
    [CorrectionAcceptanceReason.confirmedByLink]: 'Confirmed by the linked source',
    [CorrectionAcceptanceReason.confirmedInGame]: 'Confirmed in the game',
    [CorrectionAcceptanceReason.matchesSeveralSources]: 'Matches several sources',
};

export const correctionRejectionReasonLabels: Record<CorrectionRejectionReason, string> = {
    [CorrectionRejectionReason.insufficientEvidence]: 'Insufficient evidence',
    [CorrectionRejectionReason.contradictedByEvidence]: 'Contradicted by evidence',
    [CorrectionRejectionReason.duplicate]: 'Duplicate',
    [CorrectionRejectionReason.outOfScope]: 'Out of scope',
    [CorrectionRejectionReason.other]: 'Other',
};

export const auditActionLabels: Record<CorrectionAuditAction, string> = {
    [CorrectionAuditAction.proposed]: 'Proposed',
    [CorrectionAuditAction.accepted]: 'Accepted',
    [CorrectionAuditAction.rejected]: 'Rejected',
};
