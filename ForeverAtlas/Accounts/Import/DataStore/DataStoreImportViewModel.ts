// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { AdapterLayoutCommand } from '../AdapterDrift/checkAdapterDrift';
import { checkAdapterDrift } from '../AdapterDrift/checkAdapterDrift';
import type { AdapterDriftFinding } from '../AdapterDrift/Reporting/Reporting';
import { type ImportOutcome, readUtf8, refusalText } from '../importOutcome';
import type { DataStoreInventoryPreview } from './Previewing/Previewing';

const maxBytes = 8 * 1024 * 1024;

const withinLimits = (files: readonly File[]) =>
    files.length >= 2 && files.length <= 6 && files.reduce((size, file) => size + file.size, 0) <= maxBytes;

export interface DataStorePreviewCommand {
    workspaceId: Guid;
    files: string[];
    execute(): Promise<ImportOutcome<DataStoreInventoryPreview>>;
}

export interface DataStoreImportCommand {
    workspaceId: Guid;
    files: string[];
    choices: { dataStoreId: number; characterId: Guid }[];
    execute(): Promise<ImportOutcome>;
}

/** Preview → confirm flow of the DataStore importer: several files, each DataStore character mapped by the user. */
export class DataStoreImportViewModel {
    review: { files: string[]; preview: DataStoreInventoryPreview } | undefined = undefined;
    choices: Record<number, string> = {};
    busy = false;
    done = false;
    error: string | undefined = undefined;
    finding: AdapterDriftFinding | undefined = undefined;

    get chosen() {
        return Object.entries(this.choices).filter(([, target]) => target);
    }

    get duplicated() {
        return new Set(this.chosen.map(([, target]) => target)).size !== this.chosen.length;
    }

    choose(dataStoreId: number, target: string) {
        this.choices = { ...this.choices, [dataStoreId]: target };
    }

    cancel() {
        this.review = undefined;
    }

    async load(selected: readonly File[], workspaceId: string | undefined,
        commands: { drift: AdapterLayoutCommand; preview: DataStorePreviewCommand },
        messages: { tooLarge: string; previewFailed: string; unreadable: string }) {
        this.finding = undefined;
        if (selected.length === 0 || !workspaceId || this.busy) return;
        this.review = undefined;
        this.choices = {};
        this.done = false;
        this.error = undefined;
        if (!withinLimits(selected)) {
            this.error = messages.tooLarge;
            return;
        }

        this.busy = true;
        try {
            const files = await Promise.all(selected.map(readUtf8));
            const drift = await checkAdapterDrift(commands.drift, workspaceId, 'datastore', files);
            if (drift) {
                this.finding = drift;
                return;
            }
            commands.preview.workspaceId = Guid.parse(workspaceId);
            commands.preview.files = files;
            const outcome = await commands.preview.execute();
            if (!outcome.isSuccess || !outcome.response) {
                this.error = refusalText(outcome) || messages.previewFailed;
                return;
            }
            this.review = { files, preview: outcome.response };
        } catch {
            this.error = messages.unreadable;
        } finally {
            this.busy = false;
        }
    }

    async confirm(workspaceId: string | undefined, command: DataStoreImportCommand, importFailed: string) {
        const review = this.review;
        if (!review || !workspaceId || this.busy || !this.chosen.length || this.duplicated) return;
        this.busy = true;
        this.error = undefined;
        try {
            command.workspaceId = Guid.parse(workspaceId);
            command.files = review.files;
            command.choices = this.chosen.map(([id, target]) => ({ dataStoreId: Number(id), characterId: Guid.parse(target) }));
            const outcome = await command.execute();
            if (!outcome.isSuccess) {
                this.error = refusalText(outcome) || importFailed;
                return;
            }
            this.done = true;
            this.review = undefined;
        } catch {
            this.error = importFailed;
        } finally {
            this.busy = false;
        }
    }
}
