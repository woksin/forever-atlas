// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { PreviewWorkspaceMerge } from './MergePreviewing/MergePreviewing';
import type { MergeWorkspaceExport } from './Merging/Merging';
import type { WorkspaceMergeChoice } from './WorkspaceMergeChoice';
import { serverMessage } from './importOutcome.ts';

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

export interface MergeResult {
    sections: { section: string; entries: number; skipped: number }[];
    warnings: { code: string; count: number }[];
    notMergedSections: string[];
}

export type Choices = Record<string, WorkspaceMergeChoice>;

/** WorkspaceMergeChoice.skip (the generated enum is not imported so this model stays plain TypeScript). */
export const skipChoice = 0 as WorkspaceMergeChoice;

/** A section the preview does not let the player choose for: merged before, blocked, or over its limit. */
const isLocked = (section: MergeSection) => section.alreadyMerged || section.blocked || section.overLimit;

/** The choices a preview allows: a locked section, or a choice the section does not offer, is skip. */
export const effective = (preview: MergePreview, choices: Choices): Choices =>
    Object.fromEntries(preview.sections.map(section => {
        const choice = choices[section.section] ?? skipChoice;
        return [section.section, !isLocked(section) && section.choices.includes(choice) ? choice : skipChoice];
    }));

export const sameChoices = (one: Choices, other: Choices) => {
    const codes = Object.keys(one);
    return codes.length === Object.keys(other).length && codes.every(code => one[code] === other[code]);
};

const suggested = (first: MergePreview) =>
    effective(first, Object.fromEntries(first.sections.map(section => [section.section, section.suggested])));

interface Accepted { preview: MergePreview; choices: Choices }

export interface MergeTexts { refused: string; failed: string }

/**
 * Owns a merge review: the last preview the server answered with and the choices it is for (the only pair ever
 * merged), the choices shown while a new preview is on its way, and the merge outcome.
 */
export class WorkspaceMergeReviewViewModel {
    refreshing = false;
    busy = false;
    error: string | undefined = undefined;
    result: MergeResult | undefined = undefined;
    private accepted: Accepted | undefined = undefined;
    private shown: Choices | undefined = undefined;
    private asked = 0;
    private attached = false;

    attach() { this.attached = true; }
    detach() { this.attached = false; }

    acceptedFor(first: MergePreview): Accepted {
        return this.accepted ?? { preview: first, choices: suggested(first) };
    }

    choicesFor(first: MergePreview): Choices {
        return this.shown ?? this.acceptedFor(first).choices;
    }

    canConfirm(first: MergePreview) {
        return !this.busy && !this.refreshing && sameChoices(this.choicesFor(first), this.acceptedFor(first).choices);
    }

    async choose(first: MergePreview, section: string, choice: WorkspaceMergeChoice,
        workspaceId: Guid, content: string, command: PreviewWorkspaceMerge, texts: MergeTexts) {
        // One preview at a time: the selectors are disabled while one is on its way.
        if (this.busy || this.refreshing) return;
        const accepted = this.acceptedFor(first);
        const next = { ...accepted.choices, [section]: choice };
        const request = ++this.asked;
        this.shown = next;
        this.refreshing = true;
        this.error = undefined;
        let compared: MergePreview | undefined;
        let failure = texts.refused;
        try {
            command.workspaceId = workspaceId;
            command.content = content;
            command.choices = Object.entries(next).map(([code, chosen]) => ({ section: code, choice: chosen }));
            const outcome = await command.execute();
            if (outcome.isSuccess && outcome.response) compared = outcome.response as unknown as MergePreview;
            else failure = serverMessage(outcome, failure);
        } catch {
            compared = undefined;
        }
        if (!this.attached || request !== this.asked) return;
        if (compared) {
            // A section the new preview locks is reset to skip, in what is shown and in what is merged.
            const allowed = effective(compared, next);
            this.accepted = { preview: compared, choices: allowed };
            this.shown = allowed;
        } else {
            // The accepted preview still describes the accepted choices, so those are shown again.
            this.shown = accepted.choices;
            this.error = failure;
        }
        this.refreshing = false;
    }

    async confirm(first: MergePreview, workspaceId: Guid, content: string, command: MergeWorkspaceExport, texts: MergeTexts) {
        if (!this.canConfirm(first)) return;
        this.busy = true;
        this.error = undefined;
        try {
            command.workspaceId = workspaceId;
            command.content = content;
            // Only what the accepted preview describes is merged.
            command.choices = Object.entries(this.acceptedFor(first).choices)
                .filter(([, choice]) => choice !== skipChoice)
                .map(([section, choice]) => ({ section, choice }));
            const outcome = await command.execute();
            if (!this.attached) return;
            if (!outcome.isSuccess || !outcome.response) {
                this.error = serverMessage(outcome, texts.failed);
                return;
            }
            this.result = outcome.response as unknown as MergeResult;
        } catch {
            if (this.attached) this.error = texts.failed;
        } finally {
            if (this.attached) this.busy = false;
        }
    }
}
