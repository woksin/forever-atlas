// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { AdapterLayoutCommand } from './AdapterDrift/checkAdapterDrift';
import { checkAdapterDrift } from './AdapterDrift/checkAdapterDrift';
import type { AdapterDriftFinding } from './AdapterDrift/Reporting/Reporting';
import { type ImportOutcome, maxImportFileBytes, readUtf8, refusalText } from './importOutcome';

type MappedPreview = { characters: readonly { key: string; suggestedCharacterId?: { toString(): string } | null }[] };

/** Previews one SavedVariables file. */
export interface PreviewFileCommand<TPreview> {
    workspaceId: Guid;
    content: string;
    execute(): Promise<ImportOutcome<TPreview>>;
}

/** Imports the previewed file into the characters the user confirmed. */
export interface ImportFileCommand<TChoice> {
    workspaceId: Guid;
    content: string;
    choices: TChoice[];
    execute(): Promise<ImportOutcome>;
}

/** Localised sentences the view model reports. */
export interface CharacterMappedImportMessages {
    tooLarge: string;
    previewFailed: string;
    notUtf8: string;
    importFailed: string;
    inventoryFailed: string;
}

/**
 * Preview → confirm flow of an inventory importer that maps each file character to a workspace character
 * (BagSync, Syndicator). A same-name suggestion is only pre-filled, never imported without the confirm step.
 */
export class CharacterMappedImportViewModel<TPreview extends MappedPreview = MappedPreview> {
    review: { content: string; preview: TPreview } | undefined = undefined;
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

    choose(key: string, target: string) {
        this.choices = { ...this.choices, [key]: target };
    }

    cancel() {
        this.review = undefined;
    }

    async load(file: File | undefined, workspaceId: string | undefined, adapterId: string,
        commands: { drift: AdapterLayoutCommand; preview: PreviewFileCommand<TPreview> },
        messages: Pick<CharacterMappedImportMessages, 'tooLarge' | 'previewFailed' | 'notUtf8'>) {
        if (!file || !workspaceId || this.busy) return;
        this.review = undefined;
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
            const drift = await checkAdapterDrift(commands.drift, workspaceId, adapterId, [content]);
            if (drift) {
                this.finding = drift;
                return;
            }
            commands.preview.workspaceId = Guid.parse(workspaceId);
            commands.preview.content = content;
            const outcome = await commands.preview.execute();
            if (!outcome.isSuccess || !outcome.response) {
                this.error = refusalText(outcome) || messages.previewFailed;
                return;
            }
            const preview = outcome.response;
            this.choices = Object.fromEntries(preview.characters
                .filter(character => character.suggestedCharacterId != null)
                .map(character => [character.key, character.suggestedCharacterId!.toString()]));
            this.review = { content, preview };
        } catch {
            this.error = messages.notUtf8;
        } finally {
            this.busy = false;
        }
    }

    async confirm<TChoice>(workspaceId: string | undefined, command: ImportFileCommand<TChoice>,
        toChoice: (key: string, characterId: Guid) => TChoice,
        messages: Pick<CharacterMappedImportMessages, 'importFailed' | 'inventoryFailed'>) {
        const review = this.review;
        if (!review || !workspaceId || this.busy || this.chosen.length === 0 || this.duplicated) return;
        this.busy = true;
        this.error = undefined;
        try {
            command.workspaceId = Guid.parse(workspaceId);
            command.content = review.content;
            command.choices = this.chosen.map(([key, target]) => toChoice(key, Guid.parse(target)));
            const outcome = await command.execute();
            if (outcome.isSuccess) {
                this.done = true;
                this.review = undefined;
            } else {
                this.error = refusalText(outcome) || messages.importFailed;
            }
        } catch {
            this.error = messages.inventoryFailed;
        } finally {
            this.busy = false;
        }
    }
}
