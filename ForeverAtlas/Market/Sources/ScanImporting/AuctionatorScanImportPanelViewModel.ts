// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { AuctionatorScanPreview, PreviewAuctionatorScan } from '../ScanPreviewing/ScanPreviewing';
import type { useSourcesLabels } from '../useSourcesLabels';
import { AuctionatorMarketMapping, type ImportAuctionatorScan } from './ScanImporting';

type Labels = ReturnType<typeof useSourcesLabels>;

/** What one scan import needs from the view: its commands and the texts. */
export interface ScanImportContext {
    workspaceId: Guid;
    preview: PreviewAuctionatorScan;
    import: ImportAuctionatorScan;
    text: Labels['text']['scanImport'];
    fill: Labels['format']['fill'];
}

export interface ScopeDraft {
    region: string;
    ruleset: string;
    house: string;
}

export interface ChosenFile {
    name: string;
    content: string;
    modifiedAt: Date;
}

export interface Notice {
    severity: 'success' | 'warn' | 'error';
    text: string;
}

export const maxFileBytes = 16 * 1024 * 1024;

const emptyDraft: ScopeDraft = { region: '', ruleset: '', house: '' };

const isComplete = (draft: ScopeDraft | undefined): draft is ScopeDraft =>
    !!draft && !!draft.region.trim() && !!draft.ruleset.trim() && !!draft.house.trim();

const isStarted = (draft: ScopeDraft | undefined) => !!draft && (!!draft.region.trim() || !!draft.ruleset.trim() || !!draft.house.trim());

const refusal = (outcome: { isAuthorized: boolean; isValid: boolean; validationResults: { message?: string }[] }, fallback: string, notAuthorized: string) => {
    if (!outcome.isAuthorized) return notAuthorized;
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

/** Reads an Auctionator scan file, keeps the hand-entered market scope of each key in it, and imports the fully mapped ones. */
@injectable()
export class AuctionatorScanImportPanelViewModel {
    file: ChosenFile | undefined = undefined;
    preview: AuctionatorScanPreview | undefined = undefined;
    drafts: Record<string, ScopeDraft> = {};
    busy = false;
    message: Notice | undefined = undefined;

    get readable() {
        return this.preview?.markets.filter(market => market.isReadable) ?? [];
    }

    get mapped() {
        return this.readable.filter(market => isComplete(this.drafts[market.providerMarketKey]));
    }

    get halfMapped() {
        return this.readable.some(market => isStarted(this.drafts[market.providerMarketKey]) && !isComplete(this.drafts[market.providerMarketKey]));
    }

    draft(key: string, part: keyof ScopeDraft) {
        return this.drafts[key]?.[part] ?? '';
    }

    setPart(key: string, part: keyof ScopeDraft, value: string) {
        this.drafts = { ...this.drafts, [key]: { ...(this.drafts[key] ?? emptyDraft), [part]: value } };
    }

    reset() {
        this.file = undefined;
        this.preview = undefined;
        this.drafts = {};
    }

    async chooseFile(chosen: File, { preview: command, text }: ScanImportContext) {
        this.reset();
        if (chosen.size > maxFileBytes) {
            this.message = { severity: 'error', text: text.tooLarge };
            return;
        }
        this.busy = true;
        this.message = undefined;
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await chosen.arrayBuffer());
            const modifiedAt = new Date(chosen.lastModified);
            command.content = content;
            command.fileModifiedAt = modifiedAt;
            const outcome = await command.execute();
            if (outcome.isSuccess && outcome.response) {
                this.file = { name: chosen.name, content, modifiedAt };
                this.preview = outcome.response;
            } else {
                this.message = { severity: 'error', text: refusal(outcome, text.readFailed, text.notAuthorized) };
            }
        } catch {
            this.message = { severity: 'error', text: text.readFailed };
        } finally {
            this.busy = false;
        }
    }

    async importScan({ workspaceId, import: command, text, fill }: ScanImportContext) {
        const file = this.file;
        const mapped = this.mapped;
        if (!file || mapped.length === 0) return;
        this.busy = true;
        this.message = undefined;
        try {
            command.workspaceId = workspaceId;
            command.content = file.content;
            command.fileModifiedAt = file.modifiedAt;
            command.mappings = mapped.map(market => {
                const draft = this.drafts[market.providerMarketKey];
                const mapping = new AuctionatorMarketMapping();
                mapping.providerMarketKey = market.providerMarketKey;
                mapping.region = draft.region.trim();
                mapping.ruleset = draft.ruleset.trim();
                mapping.house = draft.house.trim();
                return mapping;
            });
            const result = await command.execute();
            const outcome = result.response;
            if (!result.isSuccess || !outcome) {
                this.message = { severity: 'error', text: refusal(result, text.importFailed, text.notAuthorized) };
                return;
            }
            const parts = [
                fill(text.stored, { items: outcome.items, markets: outcome.markets }),
                outcome.itemsDatedByFileTime > 0 ? fill(text.datedByFile, { count: outcome.itemsDatedByFileTime }) : '',
                outcome.rejectedRows > 0 ? fill(text.rejected, { count: outcome.rejectedRows }) : '',
                outcome.skippedItemKeys > 0 ? fill(text.skippedKeys, { count: outcome.skippedItemKeys }) : '',
                outcome.unmappedMarkets > 0 ? fill(text.unmapped, { count: outcome.unmappedMarkets }) : '',
            ];
            this.message = { severity: outcome.items > 0 ? 'success' : 'warn', text: parts.filter(Boolean).join(' ') };
            this.reset();
        } catch {
            this.message = { severity: 'error', text: text.importFailed };
        } finally {
            this.busy = false;
        }
    }
}
