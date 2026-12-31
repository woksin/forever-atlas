// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { ItemNames } from '../../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { idleFeedback, performCommand, type CommandOutcome } from '../../../../Design/Commands/commandFeedback.ts';

export interface ItemOption { id: number; name: string }
export interface GearTargetCommand {
    workspaceId: Guid;
    characterId: Guid;
    slot: number;
    itemId: number;
    execute: () => Promise<CommandOutcome>;
}

const largestItemId = 2_147_483_647;
const suggestionLimit = 50;

/** Owns the target form's draft: a slot and an item that is either picked from the catalog or typed as an id. */
export class GearTargetFormViewModel {
    slot = 1;
    input = '';
    picked: number | undefined = undefined;
    readonly saving = idleFeedback();

    get itemId() {
        if (this.picked !== undefined) return this.picked;
        const text = this.input.trim();
        return /^\d+$/.test(text) ? Number(text) : 0;
    }

    get canSave() {
        return !this.saving.busy && this.itemId > 0 && this.itemId <= largestItemId;
    }

    catalogOptions(names: ItemNames): ItemOption[] {
        return [...names].map(([id, item]) => ({ id, name: item.name })).sort((a, b) => a.name.localeCompare(b.name) || a.id - b.id);
    }

    /** Catalog entries matching the typed text by name or id; the picked entry always stays listed. */
    suggestions(options: readonly ItemOption[], label: (option: ItemOption) => string) {
        const picked = options.find(option => option.id === this.picked);
        const needle = picked && label(picked) === this.input ? '' : this.input.trim().toLowerCase();
        const matches = options.filter(option => !needle || `${option.name} ${option.id}`.toLowerCase().includes(needle)).slice(0, suggestionLimit);
        return picked && !matches.includes(picked) ? [picked, ...matches] : matches;
    }

    /** Typing drops the pick, except for the label the combo box writes back right after a pick. */
    type(text: string, label: (id: number) => string) {
        if (this.picked === undefined || label(this.picked) !== text) this.picked = undefined;
        this.input = text;
    }

    /** Takes an option key, or the text the combo box commits when the field loses focus; only an id counts as a pick. */
    pick(key: string | null) {
        const text = key?.trim() ?? '';
        this.picked = /^\d+$/.test(text) ? Number(text) : undefined;
        if (key === null) this.input = '';
    }

    async save(command: GearTargetCommand, workspaceId: Guid, characterId: Guid, fallback: string) {
        if (!this.canSave) return false;
        const saved = await performCommand(this.saving, () => {
            command.workspaceId = workspaceId;
            command.characterId = characterId;
            command.slot = this.slot;
            command.itemId = this.itemId;
            return command.execute();
        }, fallback);
        if (saved) {
            this.input = '';
            this.picked = undefined;
        }
        return saved;
    }
}
