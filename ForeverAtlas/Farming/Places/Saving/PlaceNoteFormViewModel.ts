// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { props } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { attachmentKinds, attachmentType, type AttachmentType } from '../attachmentLinks';
import type { PlaceNoteGoal, PlaceNoteRow } from '../Listing/Listing';
import type { PlaceAttachment } from '../PlaceAttachment';
import { isValidZone, parseCoordinate } from './placeNoteDraft';
import type { SavePlaceNote } from './Saving';

/** Owns the draft of one place note and its submission; the mounted draft is not overwritten by live updates. */
@injectable()
export class PlaceNoteFormViewModel {
    zone: string;
    x: string;
    y: string;
    note: string;
    kind: AttachmentType | '';
    key: string;
    busy = false;
    errors: string[] = [];
    private readonly noteId: Guid;
    private readonly isNew: boolean;
    private readonly originalAttachmentKey: string | undefined;

    constructor(@props initial: { row?: PlaceNoteRow; initialAttachment?: PlaceAttachment }) {
        const details = initial.row?.details;
        const attachment = details?.attachment ?? initial.initialAttachment;
        this.zone = details?.zone ?? '';
        this.x = details?.x?.toString() ?? '';
        this.y = details?.y?.toString() ?? '';
        this.note = details?.note ?? '';
        this.kind = attachmentType(attachment?.kind) ?? '';
        this.key = attachment?.key ?? '';
        this.noteId = initial.row?.id ?? Guid.parse(crypto.randomUUID());
        this.isNew = !initial.row;
        this.originalAttachmentKey = details?.attachment?.key;
    }

    get xValue() { return parseCoordinate(this.x); }
    get yValue() { return parseCoordinate(this.y); }
    get attachmentKey() { return this.key.trim(); }
    get zoneText() { return this.zone.trim(); }
    get validItem() { return /^\d{1,10}$/.test(this.attachmentKey) && Number(this.attachmentKey) > 0 && Number(this.attachmentKey) <= 2_147_483_647; }

    get validZone() { return isValidZone(this.zone); }

    knownGoal(goals: readonly PlaceNoteGoal[]) {
        return goals.some(goal => goal.id.toString() === this.attachmentKey);
    }

    archivedGoal(goals: readonly PlaceNoteGoal[]) {
        return this.kind === 'goal' && !this.knownGoal(goals) && !!this.attachmentKey && this.attachmentKey === this.originalAttachmentKey;
    }

    isValid(goals: readonly PlaceNoteGoal[]) {
        const validAttachment = this.kind === '' || (this.kind === 'goal' ? this.knownGoal(goals) || this.archivedGoal(goals)
            : this.kind === 'item' ? this.validItem : !!this.attachmentKey);
        return this.validZone && !!this.note.trim() && validAttachment && !Number.isNaN(this.xValue) && !Number.isNaN(this.yValue);
    }

    chooseKind(kind: AttachmentType | '') {
        this.kind = kind;
        this.key = '';
    }

    /** Resolves true when the note was saved; otherwise `errors` holds the refusal messages or the fallback sentence. */
    async save(workspaceId: Guid, goals: readonly PlaceNoteGoal[], command: SavePlaceNote, fallback: string) {
        if (!this.isValid(goals) || this.busy) return false;
        this.busy = true;
        this.errors = [];
        try {
            command.workspaceId = workspaceId;
            command.noteId = this.noteId;
            command.isNew = this.isNew;
            command.details = {
                zone: this.zoneText, x: this.xValue, y: this.yValue, note: this.note.trim(),
                attachment: this.kind ? { kind: attachmentKinds[this.kind], key: this.kind === 'item' ? String(Number(this.attachmentKey)) : this.attachmentKey } : undefined,
            };
            const outcome = await command.execute();
            if (outcome.isSuccess) return true;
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
