// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { props } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { roleOptions } from '../../../Characters/Roster/Roles/roleOptions';
import type { ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import type { RestockTemplate } from './Listing/Listing';
import type { RemoveRestockTemplate } from './Removing/Removing';
import type { SaveRestockTemplate } from './Saving/Saving';

export type TargetDraft = { itemId: number; quantity: string; note: string };
export const validQuantity = (value: string) => /^\d+$/.test(value) && Number(value) >= 1 && Number(value) <= 1_000_000;

type CommandFeedback = { busy: boolean; failed: boolean };

@injectable()
export class RestockTemplateEditorViewModel {
    name: string;
    characterClass: string;
    role: string;
    items: TargetDraft[];
    confirming = false;
    readonly saving: CommandFeedback = { busy: false, failed: false };
    readonly removing: CommandFeedback = { busy: false, failed: false };

    constructor(@props initial: { template?: RestockTemplate }) {
        // The panel keys the editor by the selection. Live updates must not overwrite the mounted draft.
        this.name = initial.template?.name ?? '';
        this.characterClass = initial.template?.class ?? '';
        this.role = initial.template?.role?.toString() ?? '';
        this.items = initial.template?.items.map(item => ({
            itemId: item.itemId, quantity: String(item.targetQuantity), note: item.note ?? '',
        })) ?? [];
    }

    get busy() {
        return this.saving.busy || this.removing.busy;
    }

    classChoices(classes: string[]) {
        return [...new Set([...classes, ...(this.characterClass ? [this.characterClass] : [])])];
    }

    isValid(catalog: ItemNames) {
        return !!this.name.trim() && (!!this.characterClass || !!this.role) && this.items.length > 0 && this.items.length <= 50 &&
            this.items.every(item => validQuantity(item.quantity) && catalog.has(item.itemId));
    }

    save(workspaceId: Guid, templateId: RestockTemplate['id'] | undefined, command: Pick<SaveRestockTemplate, 'execute'>,
        setValues: ReturnType<typeof SaveRestockTemplate.use>[1]) {
        return this.run(this.saving, () => {
            setValues({ workspaceId, templateId: templateId ?? Guid.create(), name: this.name, class: this.characterClass || undefined,
                role: roleOptions.find(option => String(option.value) === this.role)?.value,
                items: this.items.map(item => ({ itemId: item.itemId, targetQuantity: Number(item.quantity), note: item.note })),
            });
            return command.execute();
        });
    }

    remove(workspaceId: Guid, templateId: RestockTemplate['id'], command: Pick<RemoveRestockTemplate, 'execute'>,
        setValues: ReturnType<typeof RemoveRestockTemplate.use>[1]) {
        return this.run(this.removing, () => {
            setValues({ workspaceId, templateId });
            return command.execute();
        });
    }

    private async run(feedback: CommandFeedback, execute: () => Promise<{ isSuccess: boolean }>) {
        feedback.busy = true;
        feedback.failed = false;
        try {
            if ((await execute()).isSuccess) return true;
            feedback.failed = true;
            return false;
        } catch {
            feedback.failed = true;
            return false;
        } finally {
            feedback.busy = false;
        }
    }
}
