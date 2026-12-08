// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ICommandResult } from '@cratis/arc/commands';
import { Guid } from '@cratis/fundamentals';
import type { AddonFarmSessionPreview, AddonFarmSessionPreviewRow } from '../PreviewingAddon/PreviewingAddon';

export type Review = { fileName: string; content: string; preview: AddonFarmSessionPreview };

export const PendingAction = {
    Preview: 0,
    Confirm: 1,
    Import: 2,
} as const;

export type PendingAction = typeof PendingAction[keyof typeof PendingAction];

type Refusal = Pick<ICommandResult, 'isAuthorized' | 'isValid' | 'validationResults'>;

/** A generated command whose values the view model fills in before executing it. */
interface FillableCommand<TOutcome> {
    workspaceId: Guid;
    execute: () => Promise<TOutcome>;
}

type PreviewOutcome = Refusal & { isSuccess: boolean; response?: AddonFarmSessionPreview };
type ImportOutcome = Refusal & { isSuccess: boolean };

/** The generated commands and dialogs this view model drives; supplied by the view that owns their hooks. */
export interface AddonImportCollaborators {
    workspaceId: string;
    refuses: (content: string, fileName: string) => Promise<boolean>;
    previewCommand: FillableCommand<PreviewOutcome> & { content: string };
    clearPreviewCommand: () => void;
    confirm: (row: AddonFarmSessionPreviewRow) => Promise<boolean>;
    importCommand: FillableCommand<ImportOutcome> & { sessionId: AddonFarmSessionPreviewRow['sessionId']; content: string };
    clearImportCommand: () => void;
}

export interface AddonImportMessages {
    tooLarge: string;
    unreadable: string;
    previewFailed: string;
    importFailed: string;
    unauthorized: string;
}

const maximumFileSize = 16 * 1024 * 1024;

const commandFailure = (outcome: Refusal, fallback: string, unauthorized: string) => {
    if (!outcome.isAuthorized) return unauthorized;
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

/** Owns the review/accept flow of an add-on session import; the view supplies the generated commands. */
export class AddonSessionImportPanelViewModel {
    review: Review | undefined = undefined;
    acceptedIds: ReadonlySet<string> = new Set();
    pending: PendingAction | undefined = undefined;
    error: string | undefined = undefined;
    private attached = true;

    get busy() { return this.pending !== undefined; }

    detached() { this.attached = false; }

    async choose(file: File, io: AddonImportCollaborators, text: AddonImportMessages) {
        if (this.busy) return;

        this.review = undefined;
        this.error = undefined;
        if (file.size > maximumFileSize) {
            this.error = text.tooLarge;
            return;
        }

        let failure = text.unreadable;
        this.pending = PendingAction.Preview;
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await io.refuses(content, file.name)) return;
            if (!this.attached) return;

            failure = text.previewFailed;
            const outcome = await this.executePreview(io, content);
            if (!outcome.isSuccess) {
                this.error = commandFailure(outcome, failure, text.unauthorized);
                return;
            }
            if (!outcome.response) {
                this.error = failure;
                return;
            }
            this.review = { fileName: file.name, content, preview: outcome.response };
        } catch {
            this.error = failure;
        } finally {
            this.pending = undefined;
        }
    }

    async confirmImport(row: AddonFarmSessionPreviewRow, io: AddonImportCollaborators, text: AddonImportMessages) {
        const review = this.review;
        if (!review || this.busy) return;

        this.error = undefined;
        this.pending = PendingAction.Confirm;
        try {
            const confirmed = await io.confirm(row);
            // Workspace changes unmount this panel. Do not submit a confirmation for the old selection.
            if (!confirmed || !this.attached) return;

            this.pending = PendingAction.Import;
            const outcome = await this.executeImport(io, row, review.content);
            if (outcome.isSuccess) this.acceptedIds = new Set([...this.acceptedIds, row.sessionId.toString()]);
            else this.error = commandFailure(outcome, text.importFailed, text.unauthorized);
        } catch {
            this.error = text.importFailed;
        } finally {
            this.pending = undefined;
        }
    }

    private async executePreview(io: AddonImportCollaborators, content: string) {
        io.previewCommand.workspaceId = Guid.parse(io.workspaceId);
        io.previewCommand.content = content;
        try {
            return await io.previewCommand.execute();
        } finally {
            io.clearPreviewCommand();
        }
    }

    private async executeImport(io: AddonImportCollaborators, row: AddonFarmSessionPreviewRow, content: string) {
        io.importCommand.workspaceId = Guid.parse(io.workspaceId);
        io.importCommand.sessionId = row.sessionId;
        io.importCommand.content = content;
        try {
            return await io.importCommand.execute();
        } finally {
            io.clearImportCommand();
        }
    }
}
