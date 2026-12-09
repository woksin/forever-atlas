// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { ImportWorkspace } from './Importing/Importing';
import type { PreviewWorkspaceMerge } from './MergePreviewing/MergePreviewing';
import type { PreviewWorkspaceImport } from './Previewing/Previewing';
import type { MergePreview } from './WorkspaceMergeReviewViewModel';
import { serverMessage } from './importOutcome.ts';

/** The largest file the server accepts; checked first so a large file is never sent. */
export const maxBytes = 16 * 1024 * 1024;
export const maxNameLength = 80;

export interface ImportPreview {
    workspaceId: { toString(): string };
    state: number;
    sections: { section: string; restored: number; skipped: number }[];
    warnings: { code: string; count: number }[];
    unknownSections: string[];
}

export type ImportMode = 'new' | 'merge';

export interface ImportTexts {
    unreadable: string;
    tooLarge: string;
    refused: string;
    failed: string;
    mergeRefused: string;
    defaultName: string;
}

export interface ImportCommands {
    preview: PreviewWorkspaceImport;
    mergePreview: PreviewWorkspaceMerge;
    importer: ImportWorkspace;
}

/** Owns an import: the chosen target, the reviewed file, the new workspace's name and the outcome of each step. */
export class WorkspaceImportViewModel {
    chosenMode: ImportMode = 'new';
    review: { content: string; preview: ImportPreview } | undefined = undefined;
    mergeReview: { content: string; preview: MergePreview } | undefined = undefined;
    name = '';
    busy: 'reading' | 'importing' | undefined = undefined;
    error: string | undefined = undefined;
    private attached = false;

    attach() { this.attached = true; }
    detach() { this.attached = false; }

    get validName() {
        const length = this.name.trim().length;
        return length > 0 && length <= maxNameLength;
    }

    rename(name: string) { this.name = name; }

    chooseMode(mode: ImportMode) {
        this.chosenMode = mode;
        this.discard();
        this.error = undefined;
    }

    discard() {
        this.review = undefined;
        this.mergeReview = undefined;
    }

    async previewFile(load: () => Promise<Blob>, mode: ImportMode, workspaceId: Guid | undefined, commands: ImportCommands, texts: ImportTexts) {
        if (this.busy) return;

        this.discard();
        this.error = undefined;
        let failure = texts.unreadable;
        this.busy = 'reading';
        try {
            const file = await load();
            if (!this.attached) return;
            if (file.size > maxBytes) {
                this.error = texts.tooLarge;
                return;
            }
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (!this.attached) return;
            if (mode === 'merge' && workspaceId) {
                failure = texts.mergeRefused;
                commands.mergePreview.workspaceId = workspaceId;
                commands.mergePreview.content = content;
                const compared = await commands.mergePreview.execute();
                if (!this.attached) return;
                if (!compared.isSuccess || !compared.response) this.error = serverMessage(compared, failure);
                else this.mergeReview = { content, preview: compared.response as unknown as MergePreview };
                return;
            }
            failure = texts.refused;
            commands.preview.content = content;
            const outcome = await commands.preview.execute();
            if (!this.attached) return;
            if (!outcome.isSuccess || !outcome.response) {
                this.error = serverMessage(outcome, failure);
                return;
            }
            this.name = texts.defaultName;
            this.review = { content, preview: outcome.response as unknown as ImportPreview };
        } catch {
            if (this.attached) this.error = failure;
        } finally {
            if (this.attached) this.busy = undefined;
        }
    }

    /** Confirms the reviewed file as a new workspace; `imported` receives the new workspace id. */
    async confirm(command: ImportWorkspace, texts: ImportTexts, imported: (workspaceId: string) => void) {
        if (!this.review || this.busy) return;
        this.busy = 'importing';
        this.error = undefined;
        try {
            command.content = this.review.content;
            command.name = this.name.trim();
            const outcome = await command.execute();
            if (!this.attached) return;
            if (!outcome.isSuccess || !outcome.response) {
                this.error = serverMessage(outcome, texts.failed);
                return;
            }
            this.review = undefined;
            imported(outcome.response.toString());
        } catch {
            if (this.attached) this.error = texts.failed;
        } finally {
            if (this.attached) this.busy = undefined;
        }
    }
}
