// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { AdapterLayoutCommand } from '../AdapterDrift/checkAdapterDrift';
import { checkAdapterDrift } from '../AdapterDrift/checkAdapterDrift';
import type { AdapterDriftFinding } from '../AdapterDrift/Reporting/Reporting';
import type { AccountExport } from '../AccountExport';
import { maxImportFileBytes, readUtf8, type ImportOutcome } from '../importOutcome';
import { withinPortableJsonLimits } from '../Portable/withinPortableJsonLimits';
import type { ImportAccountExportOutcome } from '../Importing/Importing';
import type { ImportPreview } from './Upload';

export type Phase = 'idle' | 'previewing' | 'previewed' | 'importing' | 'done' | 'failed';
export type ImportSource = 'atlas' | 'alts' | 'portable' | 'auto';

export const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export const portableExports = (text: string): AccountExport[] | null => {
    const parsed = JSON.parse(text);
    if (!withinPortableJsonLimits(parsed)) return null;
    if (parsed?.isDemo === true) throw new Error('Demo exports are not imported as real observations.');
    const wrapped = Array.isArray(parsed?.accountExports);
    if (wrapped && parsed.schemaVersion !== 1 && parsed.schemaVersion !== 2) throw new Error('Invalid portable account export.');
    const snapshots: AccountExport[] = wrapped ? parsed.accountExports : [parsed];
    if (snapshots.length < 1 || snapshots.length > 64 || snapshots.some(snapshot => snapshot?.schemaVersion !== 1)) {
        throw new Error('Invalid portable account export.');
    }
    return snapshots;
};

type PreviewOutcome = ImportOutcome<ImportPreview> & { isValid: boolean };

export interface SavedVariablesPreviewCommand {
    content: string;
    workspaceId: Guid;
    accountToken: Guid | undefined;
    execute(): Promise<PreviewOutcome>;
}

export interface PortablePreviewCommand {
    workspaceId: Guid;
    export: AccountExport;
    execute(): Promise<ImportOutcome<ImportPreview>>;
}

export interface AccountImportCommand {
    export: AccountExport;
    workspaceId: Guid;
    execute(): Promise<ImportOutcome<ImportAccountExportOutcome>>;
}

export interface UploadMessages {
    previewFailed: string;
    tooLarge: string;
    portableLimit: string;
    fileNotPreviewed: string;
    invalidFile: string;
    unreadable: string;
    unreadablePortable: string;
    importFailed: string;
}

const emptyToken = '00000000-0000-0000-0000-000000000000';
const adapterFor = (source: ImportSource) => source === 'atlas' ? 'forever-atlas-addon' : source === 'alts' ? 'alts-forever' : 'account';

/** Preview → confirm flow of the account-export upload (SavedVariables or portable JSON, one or many snapshots). */
export class UploadImportViewModel {
    phase: Phase = 'idle';
    skippedQuickNotes = 0;
    result: ImportPreview | undefined = undefined;
    remaining: AccountExport[] = [];
    message: string | undefined = undefined;
    accountToken = '';
    finding: AdapterDriftFinding | undefined = undefined;

    private playersMetSource: string | undefined = undefined;

    get busy() {
        return this.phase === 'previewing' || this.phase === 'importing';
    }

    get itemCount() {
        const exported = this.result?.export;
        return exported && 'items' in exported && Array.isArray(exported.items) ? exported.items.length : 0;
    }

    setToken(token: string) {
        this.accountToken = token.trim();
    }

    cancel() {
        this.phase = 'idle';
        this.result = undefined;
    }

    async load(file: File | undefined, workspaceId: string | undefined, source: ImportSource,
        commands: { drift: AdapterLayoutCommand; preview: SavedVariablesPreviewCommand; portable: PortablePreviewCommand }, messages: UploadMessages) {
        if (!file || !workspaceId) return;
        this.finding = undefined;
        this.playersMetSource = undefined;
        if (file.size > maxImportFileBytes) {
            this.fail(messages.tooLarge);
            return;
        }
        this.phase = 'previewing';
        this.skippedQuickNotes = 0;
        this.message = undefined;
        this.remaining = [];
        const isPortable = source === 'portable';
        try {
            const content = await readUtf8(file);
            const id = Guid.parse(workspaceId);
            if (isPortable) {
                const exports = portableExports(content);
                if (!exports) {
                    this.fail(messages.portableLimit);
                    return;
                }
                await this.reviewNext(exports, id, commands.portable, messages);
                return;
            }
            const drift = await checkAdapterDrift(commands.drift, id, adapterFor(source), [content], file.name);
            if (drift) {
                this.finding = drift;
                this.result = undefined;
                this.phase = 'failed';
                return;
            }
            commands.preview.content = content;
            commands.preview.workspaceId = id;
            commands.preview.accountToken = Guid.parse(uuid.test(this.accountToken) ? this.accountToken : emptyToken);
            const outcome = await commands.preview.execute();
            if (outcome.isSuccess && outcome.response) {
                this.playersMetSource = content.includes('ForeverAtlasPlayersMet') ? content : undefined;
                this.result = outcome.response;
                this.phase = 'previewed';
            } else {
                this.fail(outcome.isValid ? messages.fileNotPreviewed : messages.invalidFile);
            }
        } catch {
            this.fail(isPortable ? messages.unreadablePortable : messages.unreadable);
        }
    }

    async confirm(workspaceId: string | undefined, commands: { import: AccountImportCommand; portable: PortablePreviewCommand }, messages: UploadMessages) {
        const result = this.result;
        if (!result || !workspaceId) return;
        this.phase = 'importing';
        try {
            const id = Guid.parse(workspaceId);
            commands.import.export = result.export;
            commands.import.workspaceId = id;
            const outcome = await commands.import.execute();
            if (!outcome.isSuccess) {
                this.fail(messages.importFailed);
                return;
            }
            this.skippedQuickNotes += outcome.response?.skippedQuickNotes ?? 0;
            if (this.playersMetSource) {
                const history = await fetch(`/api/workspaces/${encodeURIComponent(workspaceId)}/players-met/import`, {
                    method: 'POST', redirect: 'error', cache: 'no-store',
                    headers: { 'Content-Type': 'application/octet-stream', 'X-Atlas-Players-Met': 'import' },
                    body: new TextEncoder().encode(this.playersMetSource),
                });
                if (!history.ok && ![403, 404, 405].includes(history.status)) {
                    this.fail(messages.importFailed);
                    return;
                }
            }
            if (this.remaining.length) await this.reviewNext(this.remaining, id, commands.portable, messages);
            else this.phase = 'done';
        } catch {
            this.fail(messages.importFailed);
        } finally {
            this.playersMetSource = undefined;
        }
    }

    private fail(reason: string) {
        this.message = reason;
        this.phase = 'failed';
    }

    private async reviewNext(exports: AccountExport[], id: Guid, command: PortablePreviewCommand, messages: UploadMessages) {
        command.workspaceId = id;
        command.export = exports[0];
        const outcome = await command.execute();
        if (!outcome.isSuccess || !outcome.response) {
            this.fail(messages.previewFailed);
            return;
        }
        this.remaining = exports.slice(1);
        this.result = outcome.response;
        this.phase = 'previewed';
    }
}
