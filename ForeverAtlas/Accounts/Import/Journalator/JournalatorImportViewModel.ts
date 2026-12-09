// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { AdapterLayoutCommand } from '../AdapterDrift/checkAdapterDrift';
import { checkAdapterDrift } from '../AdapterDrift/checkAdapterDrift';
import type { AdapterDriftFinding } from '../AdapterDrift/Reporting/Reporting';
import { type ImportOutcome, readUtf8, refusalText } from '../importOutcome';
import type { JournalatorLogPreview } from './Previewing/Previewing';

const maxBytes = 4 * 1024 * 1024;

export interface JournalatorPreviewCommand {
    workspaceId: Guid;
    content: string;
    execute(): Promise<ImportOutcome<JournalatorLogPreview>>;
}

export interface JournalatorImportCommand {
    workspaceId: Guid;
    content: string;
    choices: { sourceKey: string; characterId: Guid }[];
    execute(): Promise<ImportOutcome>;
}

/** Preview → confirm flow of the Journalator importer: each logged character is mapped by the user. */
export class JournalatorImportViewModel {
    review: { content: string; preview: JournalatorLogPreview } | undefined = undefined;
    choices: Record<string, string> = {};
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

    get canConfirm() {
        return !this.busy && this.chosen.length > 0 && !this.duplicated;
    }

    choose(key: string, target: string) {
        this.choices = { ...this.choices, [key]: target };
    }

    cancel() {
        this.review = undefined;
    }

    async load(file: File | undefined, workspaceId: string | undefined,
        commands: { drift: AdapterLayoutCommand; preview: JournalatorPreviewCommand },
        messages: { tooLarge: string; previewFailed: string; unreadable: string }) {
        if (!file || !workspaceId || this.busy) return;
        this.review = undefined;
        this.done = false;
        this.error = undefined;
        this.finding = undefined;
        if (file.size > maxBytes) {
            this.error = messages.tooLarge;
            return;
        }

        this.busy = true;
        try {
            const content = await readUtf8(file);
            commands.preview.workspaceId = Guid.parse(workspaceId);
            commands.preview.content = content;
            const outcome = await commands.preview.execute();
            if (!outcome.isSuccess || !outcome.response) {
                const drift = await checkAdapterDrift(commands.drift, workspaceId, 'journalator', [content]);
                if (drift) {
                    this.finding = drift;
                    return;
                }
                this.error = refusalText(outcome) || messages.previewFailed;
                return;
            }
            const preview = outcome.response;
            this.choices = Object.fromEntries(preview.characters
                .filter(character => character.suggestedCharacterId != null)
                .map(character => [character.key, character.suggestedCharacterId!.toString()]));
            this.review = { content, preview };
        } catch {
            this.error = messages.unreadable;
        } finally {
            this.busy = false;
        }
    }

    async confirm(workspaceId: string | undefined, command: JournalatorImportCommand, importFailed: string) {
        const review = this.review;
        if (!this.canConfirm || !review || !workspaceId) return;
        this.busy = true;
        this.error = undefined;
        try {
            command.workspaceId = Guid.parse(workspaceId);
            command.content = review.content;
            command.choices = this.chosen.map(([sourceKey, target]) => ({ sourceKey, characterId: Guid.parse(target) }));
            const outcome = await command.execute();
            if (!outcome.isSuccess) {
                this.error = refusalText(outcome) || importFailed;
                return;
            }
            this.review = undefined;
            this.done = true;
        } catch {
            this.error = importFailed;
        } finally {
            this.busy = false;
        }
    }
}
