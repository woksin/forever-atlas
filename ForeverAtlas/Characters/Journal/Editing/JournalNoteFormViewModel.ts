// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { runJournalCommand, type JournalMessages } from '../journalCommand.ts';
import type { AddJournalNote } from '../Adding/Adding';
import type { EditJournalNote } from './Editing';

type Details = AddJournalNote['details'];

interface SaveRequest {
    workspaceId: Guid;
    noteId: Guid;
    /** The character a new note belongs to; ignored when editing. */
    characterId?: Guid;
    details: Details;
    editing: boolean;
    messages: JournalMessages;
}

/** The journal note form's save: one command at a time, refusals as sentences. */
export class JournalNoteFormViewModel {
    busy = false;
    errors: string[] = [];

    /** Resolves with whether the note was saved. */
    async save(request: SaveRequest, add: AddJournalNote, edit: EditJournalNote) {
        if (this.busy) return false;
        this.busy = true;
        this.errors = [];
        try {
            const { succeeded, errors } = await runJournalCommand(() => {
                const { workspaceId, noteId, characterId, details, editing } = request;
                if (editing) {
                    edit.workspaceId = workspaceId;
                    edit.noteId = noteId;
                    edit.details = details;
                    return edit.execute();
                }
                add.workspaceId = workspaceId;
                add.noteId = noteId;
                add.characterId = characterId!;
                add.details = details;
                return add.execute();
            }, request.messages);
            this.errors = errors;
            return succeeded;
        } finally {
            this.busy = false;
        }
    }
}
