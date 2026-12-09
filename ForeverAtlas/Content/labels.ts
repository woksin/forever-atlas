// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ConfidenceClass } from './ConfidenceClass';
import { ContentFactKind } from './ContentFactKind';
import { ContentFactStatus } from './ContentFactStatus';
import { ContentSubjectKind } from './ContentSubjectKind';
import { FactRejectionReason } from './FactRejectionReason';
import type { ContentText } from './contentText';

export const factKindLabels = (labels: ContentText['labels']['factKind']): Record<ContentFactKind, string> => ({
    [ContentFactKind.release]: labels.release,
    [ContentFactKind.hotfix]: labels.hotfix,
    [ContentFactKind.recipeChange]: labels.recipeChange,
    [ContentFactKind.dropChange]: labels.dropChange,
    [ContentFactKind.skillChange]: labels.skillChange,
    [ContentFactKind.restriction]: labels.restriction,
    [ContentFactKind.apiChange]: labels.apiChange,
});

export const factStatusLabels = (labels: ContentText['labels']['factStatus']): Record<ContentFactStatus, string> => ({
    [ContentFactStatus.tentative]: labels.tentative,
    [ContentFactStatus.confirmed]: labels.confirmed,
    [ContentFactStatus.rescheduled]: labels.rescheduled,
    [ContentFactStatus.cancelled]: labels.cancelled,
    [ContentFactStatus.rejected]: labels.rejected,
});

export const subjectKindLabels = (labels: ContentText['labels']['subjectKind']): Record<ContentSubjectKind, string> => ({
    [ContentSubjectKind.item]: labels.item,
    [ContentSubjectKind.recipe]: labels.recipe,
    [ContentSubjectKind.profession]: labels.profession,
    [ContentSubjectKind.activity]: labels.activity,
    [ContentSubjectKind.contentKey]: labels.contentKey,
});

export const confidenceClassLabels = (labels: ContentText['labels']['confidenceClass']): Record<ConfidenceClass, string> => ({
    [ConfidenceClass.low]: labels.low,
    [ConfidenceClass.medium]: labels.medium,
    [ConfidenceClass.high]: labels.high,
});

export const rejectionReasonLabels = (labels: ContentText['labels']['rejectionReason']): Record<FactRejectionReason, string> => ({
    [FactRejectionReason.notSupportedBySource]: labels.notSupportedBySource,
    [FactRejectionReason.duplicate]: labels.duplicate,
    [FactRejectionReason.wrongSubjects]: labels.wrongSubjects,
    [FactRejectionReason.outOfScope]: labels.outOfScope,
    [FactRejectionReason.other]: labels.other,
});

/** Mirrors the server rule: only verified facts drive plans and forecasts. */
export const drivesPlans = (status: ContentFactStatus): boolean =>
    status === ContentFactStatus.confirmed || status === ContentFactStatus.rescheduled;

/** A UTC instant as "2026-01-31 14:00 UTC"; the `unknown` label when absent. Content dates are UTC, never local time. */
export const formatInstant = (value: Date | string | undefined | null, unknown = 'Unknown'): string =>
    value == null ? unknown : `${new Date(value).toISOString().slice(0, 16).replace('T', ' ')} UTC`;

/** Reads a `datetime-local` input value as a UTC instant. */
export const parseUtcInput = (value: string): Date | undefined => {
    if (!value) return undefined;
    const parsed = new Date(`${value}Z`);
    return Number.isNaN(parsed.getTime()) ? undefined : parsed;
};
