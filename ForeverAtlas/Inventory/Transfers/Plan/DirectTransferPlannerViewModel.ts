// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { PlanDirectTransferParameters } from './Plan';
import type { InventoryOverview } from '../../Holdings/Search/Search';

export class DirectTransferPlannerViewModel {
    recipient = '';
    quantity = '1';
    private submittedRequest: Readonly<PlanDirectTransferParameters> | undefined = undefined;

    private get validQuantity() {
        const value = Number(this.quantity);
        return Number.isInteger(value) && value >= 1 && value <= 10000 ? value : undefined;
    }

    get isQuantityValid() {
        return this.validQuantity !== undefined;
    }

    findRecipientId(recipients: InventoryOverview['locations']) {
        return recipients.find(row => row.characterId.toString() === this.recipient)?.characterId;
    }

    requestFor(recipientId: Guid | undefined) {
        // An observation can temporarily omit the recipient without changing the draft.
        return recipientId ? this.submittedRequest : undefined;
    }

    editRecipient(recipient: string) {
        this.recipient = recipient;
        this.submittedRequest = undefined;
    }

    editQuantity(quantity: string) {
        this.quantity = quantity;
        this.submittedRequest = undefined;
    }

    submit(workspaceId: Guid, itemId: number, recipientId: Guid | undefined) {
        const quantity = this.validQuantity;
        if (!recipientId || quantity === undefined) return;
        this.submittedRequest = { workspaceId, itemId, recipientId, quantity };
    }
}
