// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { AdapterLayoutCommand } from '../../AdapterDrift/checkAdapterDrift';
import { checkAdapterDrift } from '../../AdapterDrift/checkAdapterDrift';
import type { AdapterDriftFinding } from '../../AdapterDrift/Reporting/Reporting';
import { type ImportOutcome, maxImportFileBytes, readUtf8, refusalText } from '../../importOutcome';
import type { AttPreview } from '../Previewing/Previewing';

type Outcome<T = unknown> = ImportOutcome<T> & { isAuthorized: boolean };

export interface AttPreviewCommand {
    workspaceId: Guid;
    account: string;
    content: string;
    execute(): Promise<Outcome<AttPreview>>;
}

export interface AttImportCommand {
    workspaceId: Guid;
    account: string;
    content: string;
    execute(): Promise<Outcome>;
}

export interface AttMessages {
    tooLarge: string;
    unreadable: string;
    previewFailed: string;
    importFailed: string;
    unauthorized: string;
    accepted: string;
}

const failureMessage = (outcome: Outcome, fallback: string, unauthorized: string) =>
    !outcome.isAuthorized ? unauthorized : refusalText(outcome) || fallback;

/** Preview → accept flow of the AllTheThings importer for one account alias. */
export class AllTheThingsImportViewModel {
    account = '';
    review: { fileName: string; content: string; preview: AttPreview } | undefined = undefined;
    busy = false;
    error: string | undefined = undefined;
    notice: string | undefined = undefined;
    finding: AdapterDriftFinding | undefined = undefined;

    get canChooseFile() {
        return !this.busy && !!this.account.trim();
    }

    changeAccount(account: string) {
        this.account = account;
        this.review = undefined;
        this.error = undefined;
        this.notice = undefined;
    }

    async load(file: File | undefined, workspaceId: Guid,
        commands: { drift: AdapterLayoutCommand; preview: AttPreviewCommand; clearPreview: () => void }, messages: AttMessages) {
        if (!file || this.busy) return;

        this.review = undefined;
        this.error = undefined;
        this.notice = undefined;
        this.finding = undefined;
        if (file.size > maxImportFileBytes) {
            this.error = messages.tooLarge;
            return;
        }

        let failure = messages.unreadable;
        this.busy = true;
        try {
            const content = await readUtf8(file);
            const drift = await checkAdapterDrift(commands.drift, workspaceId, 'allthethings', [content]);
            if (drift) {
                this.finding = drift;
                return;
            }
            failure = messages.previewFailed;
            commands.preview.workspaceId = workspaceId;
            commands.preview.account = this.account.trim();
            commands.preview.content = content;
            const outcome = await commands.preview.execute();
            if (outcome.isSuccess && outcome.response) {
                this.review = { fileName: file.name, content, preview: outcome.response };
            } else {
                this.error = failureMessage(outcome, failure, messages.unauthorized);
            }
        } catch {
            this.error = failure;
        } finally {
            commands.clearPreview();
            this.busy = false;
        }
    }

    async accept(workspaceId: Guid, commands: { import: AttImportCommand; clearImport: () => void }, messages: AttMessages) {
        const review = this.review;
        if (!review || review.preview.alreadyImported || this.busy) return;

        const failure = messages.importFailed;
        this.error = undefined;
        this.busy = true;
        try {
            commands.import.workspaceId = workspaceId;
            commands.import.account = review.preview.account;
            commands.import.content = review.content;
            const outcome = await commands.import.execute();
            if (outcome.isSuccess) {
                this.review = undefined;
                this.notice = messages.accepted;
            } else {
                this.error = failureMessage(outcome, failure, messages.unauthorized);
            }
        } catch {
            this.error = failure;
        } finally {
            commands.clearImport();
            this.busy = false;
        }
    }
}
