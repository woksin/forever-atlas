// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';

/** The parts of the preview response this screen shows. */
export interface Preview {
    characterName: unknown;
    source: unknown;
    sets: { name: string; itemSlots: number; emptySlots: number }[];
    replacedCount: number;
    skipped: { label: string; count: number }[];
}

export type Review = { fileName: string; content: string; preview: Preview };

interface Outcome {
    isSuccess: boolean;
    isAuthorized: boolean;
    isValid: boolean;
    validationResults: readonly { message?: string }[];
    response?: unknown;
}

/** A command proxy the view obtained with `use()`, and how to reset it after one run. */
export interface ImportCommandPort {
    command: { workspaceId: Guid; characterId: Guid; content: string; execute(): Promise<Outcome> };
    clear: () => void;
}

/** What the view supplies: the drift check, the workspace and character, and the two command proxies. */
export interface GearSetsImportPorts {
    refusesDrift: (content: string, fileName: string) => Promise<boolean>;
    clearDrift: () => void;
    workspaceId: Guid;
    characterId: Guid;
    preview: ImportCommandPort;
    import: ImportCommandPort;
}

const run = async ({ command, clear }: ImportCommandPort, { workspaceId, characterId }: GearSetsImportPorts, content: string) => {
    try {
        command.workspaceId = workspaceId;
        command.characterId = characterId;
        command.content = content;
        return await command.execute();
    } finally {
        clear();
    }
};

export interface GearSetsImportMessages {
    unauthorized: string;
    tooLarge: string;
    readFailed: string;
    previewFailed: string;
    importFailed: string;
}

const largestFile = 16 * 1024 * 1024;

const commandFailure = (outcome: Outcome, fallback: string, unauthorized: string) => {
    if (!outcome.isAuthorized) return unauthorized;
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

/** Owns the two-step import: choose a file to preview it, then confirm to import. */
export class GearSetsImportViewModel {
    review: Review | undefined = undefined;
    busy = false;
    done = false;
    error: string | undefined = undefined;
    private attached = false;

    attach() { this.attached = true; }
    detach() { this.attached = false; }

    async choose(file: Pick<File, 'name' | 'size' | 'arrayBuffer'>, ports: GearSetsImportPorts, messages: GearSetsImportMessages) {
        if (this.busy) return;

        this.review = undefined;
        this.done = false;
        this.error = undefined;
        ports.clearDrift();
        if (file.size > largestFile) {
            this.error = messages.tooLarge;
            return;
        }

        let failure = messages.readFailed;
        this.busy = true;
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await ports.refusesDrift(content, file.name)) return;
            if (!this.attached) return;
            failure = messages.previewFailed;
            const outcome = await run(ports.preview, ports, content);
            if (!outcome.isSuccess || !outcome.response) {
                this.error = commandFailure(outcome, failure, messages.unauthorized);
                return;
            }
            this.review = { fileName: file.name, content, preview: outcome.response as Preview };
        } catch {
            this.error = failure;
        } finally {
            this.busy = false;
        }
    }

    get canConfirm() {
        const preview = this.review?.preview;
        return !!preview && !this.busy && (preview.sets.length > 0 || preview.replacedCount > 0);
    }

    async confirm(ports: GearSetsImportPorts, messages: GearSetsImportMessages) {
        if (!this.review || this.busy) return;
        this.busy = true;
        this.error = undefined;
        try {
            const outcome = await run(ports.import, ports, this.review.content);
            if (outcome.isSuccess) {
                this.done = true;
                this.review = undefined;
            } else {
                this.error = commandFailure(outcome, messages.importFailed, messages.unauthorized);
            }
        } catch {
            this.error = messages.importFailed;
        } finally {
            this.busy = false;
        }
    }
}
