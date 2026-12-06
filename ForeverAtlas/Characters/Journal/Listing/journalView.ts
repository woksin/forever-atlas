// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { JournalNotesInWorkspace, type JournalNote } from './Listing';

export const journalLink = (workspaceId: Guid, characterId?: string) => {
    const params = new URLSearchParams({ workspace: workspaceId.toString() });
    if (characterId) params.set('character', characterId);
    return `/characters/journal?${params}`;
};

export const useJournalNotes = (workspaceId: Guid) => {
    const [result] = JournalNotesInWorkspace.use({ workspaceId });
    return { result, book: result.data.find(row => row.id.toString() === workspaceId.toString()) };
};

export const newestFirst = (left: JournalNote, right: JournalNote) =>
    new Date(right.pinnedAt ?? 0).getTime() - new Date(left.pinnedAt ?? 0).getTime() ||
    new Date(right.createdAt).getTime() - new Date(left.createdAt).getTime() || left.id.toString().localeCompare(right.id.toString());

export const latestPinned = (notes: readonly JournalNote[] | undefined, characterId?: string) =>
    notes?.filter(note => note.pinnedAt && (!characterId || note.characterId.toString() === characterId)).sort(newestFirst)[0];
