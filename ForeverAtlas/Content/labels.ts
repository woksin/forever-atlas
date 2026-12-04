// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ConfidenceClass } from './ConfidenceClass';
import { ContentFactKind } from './ContentFactKind';
import { ContentFactStatus } from './ContentFactStatus';
import { ContentSubjectKind } from './ContentSubjectKind';
import { FactRejectionReason } from './FactRejectionReason';

export const factKindLabels: Record<ContentFactKind, string> = {
    [ContentFactKind.release]: 'Release',
    [ContentFactKind.hotfix]: 'Hotfix',
    [ContentFactKind.recipeChange]: 'Recipe change',
    [ContentFactKind.dropChange]: 'Drop change',
    [ContentFactKind.skillChange]: 'Skill change',
    [ContentFactKind.restriction]: 'Restriction',
    [ContentFactKind.apiChange]: 'API change',
};

export const factStatusLabels: Record<ContentFactStatus, string> = {
    [ContentFactStatus.tentative]: 'Tentative',
    [ContentFactStatus.confirmed]: 'Confirmed',
    [ContentFactStatus.rescheduled]: 'Rescheduled',
    [ContentFactStatus.cancelled]: 'Cancelled',
    [ContentFactStatus.rejected]: 'Rejected',
};

export const subjectKindLabels: Record<ContentSubjectKind, string> = {
    [ContentSubjectKind.item]: 'Item',
    [ContentSubjectKind.recipe]: 'Recipe',
    [ContentSubjectKind.profession]: 'Profession',
    [ContentSubjectKind.activity]: 'Activity',
    [ContentSubjectKind.contentKey]: 'Content',
};

export const confidenceClassLabels: Record<ConfidenceClass, string> = {
    [ConfidenceClass.low]: 'Low',
    [ConfidenceClass.medium]: 'Medium',
    [ConfidenceClass.high]: 'High',
};

export const rejectionReasonLabels: Record<FactRejectionReason, string> = {
    [FactRejectionReason.notSupportedBySource]: 'Not supported by the source',
    [FactRejectionReason.duplicate]: 'Duplicate',
    [FactRejectionReason.wrongSubjects]: 'Wrong subjects',
    [FactRejectionReason.outOfScope]: 'Out of scope',
    [FactRejectionReason.other]: 'Other',
};

/** Mirrors the server rule: only verified facts drive plans and forecasts. */
export const drivesPlans = (status: ContentFactStatus): boolean =>
    status === ContentFactStatus.confirmed || status === ContentFactStatus.rescheduled;

/** A UTC instant as "2026-01-31 14:00 UTC"; "Unknown" when absent. Content dates are UTC, never local time. */
export const formatInstant = (value: Date | string | undefined | null): string =>
    value == null ? 'Unknown' : `${new Date(value).toISOString().slice(0, 16).replace('T', ' ')} UTC`;

/** Reads a `datetime-local` input value as a UTC instant. */
export const parseUtcInput = (value: string): Date | undefined => {
    if (!value) return undefined;
    const parsed = new Date(`${value}Z`);
    return Number.isNaN(parsed.getTime()) ? undefined : parsed;
};
