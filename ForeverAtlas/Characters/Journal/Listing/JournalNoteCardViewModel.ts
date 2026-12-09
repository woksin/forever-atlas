// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { runJournalCommand, type JournalMessages } from '../journalCommand.ts';
import type { DeleteJournalNote } from '../Deleting/Deleting';
import type { PinJournalNote } from '../Pinning/Pinning';
import type { JournalNote } from './Listing';

/** One journal note card: the delete confirmation and the pin and delete commands, one at a time. */
export class JournalNoteCardViewModel {
    confirming = false;
    busy = false;
    errors: string[] = [];

    confirmDelete(confirming: boolean) {
        this.confirming = confirming;
    }

    togglePin(command: PinJournalNote, workspaceId: Guid, note: JournalNote, messages: JournalMessages) {
        return this.run(() => {
            command.workspaceId = workspaceId;
            command.noteId = note.id;
            command.pinned = !note.pinnedAt;
            return command.execute();
        }, messages);
    }

    remove(command: DeleteJournalNote, workspaceId: Guid, note: JournalNote, messages: JournalMessages) {
        return this.run(() => {
            command.workspaceId = workspaceId;
            command.noteId = note.id;
            return command.execute();
        }, messages);
    }

    private async run(execute: Parameters<typeof runJournalCommand>[0], messages: JournalMessages) {
        if (this.busy) return;
        this.busy = true;
        this.errors = [];
        try {
            const { errors } = await runJournalCommand(execute, messages);
            this.errors = errors;
        } finally {
            this.busy = false;
        }
    }
}
