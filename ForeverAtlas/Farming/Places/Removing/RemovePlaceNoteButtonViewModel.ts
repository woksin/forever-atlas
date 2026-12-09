// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { PlaceNoteRow } from '../Listing/Listing';
import type { RemovePlaceNote } from './Removing';

/** Owns the confirmation step and the removal of one place note. */
@injectable()
export class RemovePlaceNoteButtonViewModel {
    confirming = false;
    busy = false;
    succeeded = false;
    errors: string[] = [];

    /** Resolves true when the note was removed; otherwise `errors` holds the refusal messages or the fallback sentence. */
    async remove(workspaceId: Guid, row: PlaceNoteRow, command: RemovePlaceNote, fallback: string) {
        this.busy = true;
        this.succeeded = false;
        this.errors = [];
        try {
            command.workspaceId = workspaceId;
            command.noteId = row.id;
            const outcome = await command.execute();
            if (outcome.isSuccess) {
                this.succeeded = true;
                return true;
            }
            const messages = (outcome.validationResults ?? []).map(result => result.message).filter((message): message is string => !!message);
            this.errors = messages.length > 0 ? messages : [fallback];
            return false;
        } catch {
            this.errors = [fallback];
            return false;
        } finally {
            this.busy = false;
        }
    }
}
