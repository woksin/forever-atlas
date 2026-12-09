// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { PreviewShoppingLists, ShoppingListPreview } from './Previewing';

export const maxFileBytes = 16 * 1024 * 1024;
export const maxExportBytes = 256 * 1024;

/** Holds the pasted export and previews it (or a chosen SavedVariables file) as shopping lists. */
@injectable()
export class ShoppingListImportPanelViewModel {
    pasted = '';
    preview: ShoppingListPreview | undefined = undefined;
    readonly feedback: CommandFeedback = idleFeedback();

    get busy() {
        return this.feedback.busy;
    }

    get failed() {
        return this.feedback.errors.length > 0;
    }

    paste(value: string) {
        this.preview = undefined;
        this.pasted = value.slice(0, maxExportBytes + 1);
    }

    /** Previews a pasted export or a file; an oversize input is refused without reaching the server. */
    async previewInput(command: PreviewShoppingLists, workspaceId: Guid, input: File | string, failure: string) {
        this.preview = undefined;
        await performCommand(this.feedback, async () => {
            const fromFile = typeof input !== 'string';
            if (fromFile ? input.size > maxFileBytes : new TextEncoder().encode(input).length > maxExportBytes)
                return { isSuccess: false };
            command.workspaceId = workspaceId;
            command.savedVariables = fromFile;
            command.content = fromFile ? new TextDecoder('utf-8', { fatal: true }).decode(await input.arrayBuffer()) : input;
            try {
                const result = await command.execute();
                if (result.isSuccess && result.response) {
                    this.preview = result.response;
                    return { isSuccess: true };
                }
                return { isSuccess: false };
            } finally {
                command.content = '';
            }
        }, failure);
    }
}
