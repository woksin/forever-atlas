// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { props } from '@cratis/arc.react.mvvm';
import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetItemReserve } from './Reserve';

const maximumQuantity = 1000000;

/** Holds the draft of one item's reserve (amount and label) and the feedback of saving it. */
@injectable()
export class ReserveEditorViewModel {
    amount: number | null;
    label: string;
    readonly saving = idleFeedback();

    constructor(@props initial: { quantity: number; earmark: string }) {
        // The page keys the editor by item, so live updates never overwrite a mounted draft.
        this.amount = initial.quantity;
        this.label = initial.earmark;
    }

    get isValid() {
        return this.amount !== null && Number.isInteger(this.amount) && this.amount >= 0 && this.amount <= maximumQuantity;
    }

    get busy() {
        return this.saving.busy;
    }

    setAmount(amount: number | null) {
        this.amount = amount;
    }

    setLabel(label: string) {
        this.label = label;
    }

    save(command: SetItemReserve, workspaceId: SetItemReserve['workspaceId'], itemId: number, failure: string) {
        return performCommand(this.saving, () => {
            command.workspaceId = workspaceId;
            command.itemId = itemId;
            command.quantity = this.amount!;
            command.earmark = this.label.trim();
            return command.execute();
        }, failure);
    }
}
