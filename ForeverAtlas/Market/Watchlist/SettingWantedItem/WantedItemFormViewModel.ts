// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { ItemPasteValue } from '../../../Inventory/ItemCatalog/Resolving/ItemPasteInput';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import { parsePrice } from '../../marketFormat';
import type { SetWantedItem } from './SettingWantedItem';

const validTarget = (copper: number) => copper > 0 && Number.isSafeInteger(copper);

/** The fields of one wanted-item entry; each shows the item being edited until the user changes it. */
@injectable()
export class WantedItemFormViewModel {
    draftItem: ItemPasteValue = { text: '' };
    readonly feedback: CommandFeedback = idleFeedback();
    private typedOwner: string | undefined = undefined;
    private typedTarget: string | undefined = undefined;
    private typedNote: string | undefined = undefined;

    ownerId(editingOwner?: string) { return this.typedOwner ?? editingOwner ?? ''; }
    target(editingTarget?: string) { return this.typedTarget ?? editingTarget ?? ''; }
    note(editingNote?: string) { return this.typedNote ?? editingNote ?? ''; }

    get busy() {
        return this.feedback.busy;
    }

    setOwner(value: string) { this.typedOwner = value; }
    setTarget(value: string) { this.typedTarget = value; }
    setNote(value: string) { this.typedNote = value; }
    setItem(value: ItemPasteValue) { this.draftItem = value; }

    invalidTarget(target: string) {
        return !!target.trim() && !validTarget(parsePrice(target) ?? 0);
    }

    async save(command: SetWantedItem, workspaceId: Guid, ownerId: Guid, itemId: number, target: string, note: string, failure: string) {
        return performCommand(this.feedback, () => {
            command.workspaceId = workspaceId;
            command.ownerId = ownerId;
            command.itemId = itemId;
            command.targetCopper = parsePrice(target);
            command.note = note.trim() || undefined;
            return command.execute();
        }, failure);
    }
}
