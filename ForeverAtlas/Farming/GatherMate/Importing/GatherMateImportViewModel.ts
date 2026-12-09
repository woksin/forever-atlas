// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { ImportGatherMateNodes } from './Importing';

const maxBytes = 16 * 1024 * 1024;

/** The refusal and failure sentences of an import, from the module's text tree. */
export type GatherMateImportMessages = Readonly<{
    tooLarge: string; unauthorized: string; failed: string; unreadable: string; accepted: string;
}>;

/** What the import needs from the adapter drift check: refuse a file whose layout drifted, and clear the last finding. */
export type GatherMateDriftCheck = Readonly<{
    clear: () => void;
    refuses: (workspaceId: string, adapter: string, contents: string[]) => Promise<boolean>;
}>;

/** Owns the chosen file and the outcome of importing one GatherMate2 file. */
@injectable()
export class GatherMateImportViewModel {
    file: File | undefined = undefined;
    pending = false;
    message: string | undefined = undefined;
    error: string | undefined = undefined;

    choose(file: File | undefined) {
        this.file = file;
        this.message = undefined;
        this.error = undefined;
    }

    async importFile(workspaceId: string, command: ImportGatherMateNodes, drift: GatherMateDriftCheck, messages: GatherMateImportMessages, clearCommand: () => void) {
        const file = this.file;
        if (!file || this.pending) return;
        this.message = undefined;
        this.error = undefined;
        drift.clear();
        if (file.size > maxBytes) {
            this.error = messages.tooLarge;
            return;
        }

        this.pending = true;
        try {
            command.workspaceId = Guid.parse(workspaceId);
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await drift.refuses(workspaceId, 'gathermate2', [content])) return;
            command.content = content;
            const outcome = await command.execute();
            if (!outcome.isSuccess) {
                this.error = !outcome.isAuthorized
                    ? messages.unauthorized
                    : outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || messages.failed;
                return;
            }
            this.message = messages.accepted;
        } catch {
            this.error = messages.unreadable;
        } finally {
            clearCommand();
            this.pending = false;
        }
    }
}
