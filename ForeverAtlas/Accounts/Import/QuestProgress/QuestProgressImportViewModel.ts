// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { AdapterLayoutCommand } from '../AdapterDrift/checkAdapterDrift';
import { checkAdapterDrift } from '../AdapterDrift/checkAdapterDrift';
import type { AdapterDriftFinding } from '../AdapterDrift/Reporting/Reporting';
import { type ImportOutcome, maxImportFileBytes, readUtf8, refusalText } from '../importOutcome';
import type { QuestProgressPreview } from './Previewing/Previewing';

export interface QuestProgressPreviewCommand {
    content: string;
    execute(): Promise<ImportOutcome<QuestProgressPreview>>;
}

export interface QuestProgressImportCommand {
    workspaceId: Guid;
    characterId: Guid;
    sourceCharacter: string;
    content: string;
    execute(): Promise<ImportOutcome>;
}

/** Preview → confirm flow of the quest-progress importer: one file character is imported into one Atlas character. */
export class QuestProgressImportViewModel {
    review: { content: string; preview: QuestProgressPreview } | undefined = undefined;
    sourceCharacter = '';
    target = '';
    busy = false;
    done = false;
    error: string | undefined = undefined;
    finding: AdapterDriftFinding | undefined = undefined;

    get canConfirm() {
        return !this.busy && !!this.sourceCharacter && !!this.target;
    }

    chooseSource(key: string) {
        this.sourceCharacter = key;
        this.done = false;
    }

    chooseTarget(characterId: string) {
        this.target = characterId;
        this.done = false;
    }

    async load(file: File | undefined, workspaceId: string | undefined,
        commands: { drift: AdapterLayoutCommand; preview: QuestProgressPreviewCommand },
        messages: { tooLarge: string; previewFailed: string; unreadable: string }) {
        if (!file || !workspaceId || this.busy) return;
        this.review = undefined;
        this.sourceCharacter = '';
        this.target = '';
        this.done = false;
        this.error = undefined;
        this.finding = undefined;
        if (file.size > maxImportFileBytes) {
            this.error = messages.tooLarge;
            return;
        }

        this.busy = true;
        try {
            const content = await readUtf8(file);
            const drift = await checkAdapterDrift(commands.drift, workspaceId, 'quest', [content], file.name);
            if (drift) {
                this.finding = drift;
                return;
            }
            commands.preview.content = content;
            const outcome = await commands.preview.execute();
            if (!outcome.isSuccess || !outcome.response) {
                this.error = refusalText(outcome) || messages.previewFailed;
                return;
            }
            const preview = outcome.response;
            this.review = { content, preview };
            if (preview.characters.length === 1) this.sourceCharacter = preview.characters[0].key;
        } catch {
            this.error = messages.unreadable;
        } finally {
            this.busy = false;
        }
    }

    async confirm(workspaceId: string | undefined, command: QuestProgressImportCommand, importFailed: string) {
        const review = this.review;
        if (!workspaceId || !review || !this.sourceCharacter || !this.target || this.busy) return;
        this.busy = true;
        this.error = undefined;
        this.done = false;
        try {
            command.workspaceId = Guid.parse(workspaceId);
            command.characterId = Guid.parse(this.target);
            command.sourceCharacter = this.sourceCharacter;
            command.content = review.content;
            const outcome = await command.execute();
            if (outcome.isSuccess) {
                this.done = true;
                this.sourceCharacter = '';
                this.target = '';
            } else {
                this.error = refusalText(outcome) || importFailed;
            }
        } catch {
            this.error = importFailed;
        } finally {
            this.busy = false;
        }
    }
}
