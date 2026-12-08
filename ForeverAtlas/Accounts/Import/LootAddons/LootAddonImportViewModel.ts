// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { AdapterLayoutCommand } from '../AdapterDrift/checkAdapterDrift';
import { checkAdapterDrift } from '../AdapterDrift/checkAdapterDrift';
import type { AdapterDriftFinding } from '../AdapterDrift/Reporting/Reporting';
import type { ImportOutcome } from '../importOutcome';
import { readUtf8 } from '../importOutcome';
import type { LootAddonImportSummary } from './Importing/Importing';
import type { LootAddonPreview } from './Previewing/Previewing';

const maxBytes = 12 * 1024 * 1024;

export interface LootAddonPreviewCommand {
    workspaceId: Guid;
    adapterId: string;
    content: string;
    execute(): Promise<ImportOutcome<LootAddonPreview>>;
}

export interface LootAddonRecordCommand {
    workspaceId: Guid;
    adapterId: string;
    content: string;
    execute(): Promise<ImportOutcome<LootAddonImportSummary>>;
}

/** Preview → confirm flow of the loot-addon (Gargul, RCLootCouncil) importer. */
export class LootAddonImportViewModel {
    adapter = 'gargul';
    review: { content: string; result: LootAddonPreview } | undefined = undefined;
    busy = false;
    done: LootAddonImportSummary | undefined = undefined;
    error: string | undefined = undefined;
    finding: AdapterDriftFinding | undefined = undefined;

    get unmatchedReserveRows() {
        return this.done?.unmatchedReserveRows ?? this.review?.result.unmatchedReserveRows ?? 0;
    }

    chooseAdapter(adapter: string) {
        this.adapter = adapter;
        this.clear();
    }

    private clear() {
        this.review = undefined;
        this.error = undefined;
        this.done = undefined;
        this.finding = undefined;
    }

    async load(file: File | undefined, workspaceId: string | undefined,
        commands: { drift: AdapterLayoutCommand; preview: LootAddonPreviewCommand },
        messages: { tooLarge: string; unreadable: string; previewFailed: string }) {
        if (!file || !workspaceId || this.busy) return;
        this.clear();
        if (file.size > maxBytes) {
            this.error = messages.tooLarge;
            return;
        }
        this.busy = true;
        try {
            let content: string;
            try {
                content = await readUtf8(file);
            } catch {
                this.error = messages.unreadable;
                return;
            }
            const drift = await checkAdapterDrift(commands.drift, workspaceId, this.adapter, [content]);
            if (drift) {
                this.finding = drift;
                return;
            }
            commands.preview.workspaceId = Guid.parse(workspaceId);
            commands.preview.adapterId = this.adapter;
            commands.preview.content = content;
            const outcome = await commands.preview.execute();
            if (!outcome.isSuccess || !outcome.response) {
                this.error = messages.previewFailed;
                return;
            }
            this.review = { content, result: outcome.response };
        } catch {
            this.error = messages.previewFailed;
        } finally {
            this.busy = false;
        }
    }

    async confirm(workspaceId: string | undefined, command: LootAddonRecordCommand, importFailed: string) {
        const review = this.review;
        if (!review?.result.characters.length || !workspaceId || this.busy) return;
        this.busy = true;
        this.error = undefined;
        try {
            command.workspaceId = Guid.parse(workspaceId);
            command.adapterId = this.adapter;
            command.content = review.content;
            const outcome = await command.execute();
            if (!outcome.isSuccess || !outcome.response) {
                this.error = importFailed;
                return;
            }
            this.review = undefined;
            this.done = outcome.response;
        } catch {
            this.error = importFailed;
        } finally {
            this.busy = false;
        }
    }
}
