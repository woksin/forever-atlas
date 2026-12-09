// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { PreviewSavedPrices, SavedPricesPreview } from '../SavedPricePreviewing/SavedPricePreviewing';
import type { useSourcesLabels } from '../useSourcesLabels';
import type { ImportSavedPrices } from './SavedPriceImporting';

type Labels = ReturnType<typeof useSourcesLabels>;

/** The scan file the user chose, with what the server read from it. */
export interface ChosenFile {
    name: string;
    content: string;
    preview: SavedPricesPreview;
}

/** What the import needs from the view: its commands, the drift check and the texts. */
export interface SavedPriceImportContext {
    sourceId: 'ahdb-scan' | 'auctioneer-classic-era-scan';
    workspaceId: Guid;
    preview: PreviewSavedPrices;
    import: ImportSavedPrices;
    drift: { clear: () => void; refuses: (workspaceId: Guid, adapterId: string, files: string[]) => Promise<boolean> };
    text: Labels['text']['savedImport'];
    fill: Labels['format']['fill'];
}

export const maxFileBytes = 16 * 1024 * 1024;
export const maxItems = 25000;
const validScopePart = /^[a-z0-9][a-z0-9 -]{0,39}$/i;

const validationMessage = (outcome: { isAuthorized: boolean; isValid: boolean; validationResults: { message?: string }[] }, fallback: string, notAuthorized: string) =>
    !outcome.isAuthorized ? notAuthorized
        : !outcome.isValid ? outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback : fallback;

/** Reads one saved-price scan file, lets the user scope it, and imports the chosen board once confirmed. */
@injectable()
export class SavedPriceImportPanelViewModel {
    file: ChosenFile | undefined = undefined;
    boardKey = '';
    region = '';
    ruleset = '';
    house = '';
    confirmed = false;
    busy = false;
    message: { severity: 'success' | 'error'; text: string } | undefined = undefined;

    get board() {
        return this.file?.preview.boards.find(candidate => candidate.key === this.boardKey);
    }

    get canImport() {
        const board = this.board;
        return !this.busy && this.confirmed && !!board && board.items <= maxItems
            && [this.region, this.ruleset, this.house].every(part => validScopePart.test(part.trim()));
    }

    /** Changing any part of the scope withdraws the confirmation. */
    chooseBoard(key: string) { this.boardKey = key; this.confirmed = false; }
    setRegion(value: string) { this.region = value; this.confirmed = false; }
    setRuleset(value: string) { this.ruleset = value; this.confirmed = false; }
    setHouse(value: string) { this.house = value; this.confirmed = false; }
    confirm(value: boolean) { this.confirmed = value; }

    reset() {
        this.file = undefined;
        this.boardKey = '';
        this.region = '';
        this.ruleset = '';
        this.house = '';
        this.confirmed = false;
    }

    async chooseFile(chosen: File, context: SavedPriceImportContext) {
        const { text, drift, preview: command, sourceId, workspaceId } = context;
        this.reset();
        this.message = undefined;
        drift.clear();
        if (chosen.size > maxFileBytes) {
            this.message = { severity: 'error', text: text.tooLarge };
            return;
        }
        this.busy = true;
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await chosen.arrayBuffer());
            if (await drift.refuses(workspaceId, sourceId === 'auctioneer-classic-era-scan' ? 'auctioneer' : 'auction-house-database', [content])) return;
            command.sourceId = sourceId;
            command.content = content;
            const outcome = await command.execute();
            if (outcome.isSuccess && outcome.response) {
                this.file = { name: chosen.name, content, preview: outcome.response };
            } else {
                this.message = { severity: 'error', text: validationMessage(outcome, text.readFailed, text.notAuthorized) };
            }
        } catch {
            this.message = { severity: 'error', text: text.readFailed };
        } finally {
            command.content = '';
            this.busy = false;
        }
    }

    async importPrices(context: SavedPriceImportContext) {
        const { text, fill, import: command, sourceId, workspaceId } = context;
        const file = this.file;
        if (!file || !this.canImport) return;
        this.busy = true;
        this.message = undefined;
        try {
            command.workspaceId = workspaceId;
            command.sourceId = sourceId;
            command.content = file.content;
            command.boardKey = this.boardKey;
            command.region = this.region.trim();
            command.ruleset = this.ruleset.trim();
            command.house = this.house.trim();
            command.confirmed = this.confirmed;
            const outcome = await command.execute();
            if (outcome.isSuccess && outcome.response) {
                this.message = { severity: 'success', text: fill(text.imported, { items: outcome.response.items, skipped: outcome.response.skippedRows }) };
                this.reset();
            } else {
                this.message = { severity: 'error', text: validationMessage(outcome, text.importFailed, text.notAuthorized) };
            }
        } catch {
            this.message = { severity: 'error', text: text.importFailed };
        } finally {
            command.content = '';
            this.busy = false;
        }
    }
}
