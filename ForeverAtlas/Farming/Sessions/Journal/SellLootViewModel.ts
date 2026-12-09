// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { FarmSaleChannel } from '../FarmSaleChannel';
import type { RecordFarmLootSale } from '../RecordingSale/RecordingSale';

@injectable()
export class SellLootViewModel {
    readonly feedback = idleFeedback();

    get busy() { return this.feedback.busy; }
    get error() { return this.feedback.errors.join(' ') || undefined; }

    recordSale(command: RecordFarmLootSale, sessionId: unknown, itemId: number, quantity: number, netProceeds: number, channel: FarmSaleChannel, failure: string) {
        return performCommand(this.feedback, () => {
            command.sessionId = sessionId as never;
            command.itemId = itemId;
            command.quantity = quantity;
            command.netProceeds = netProceeds as never;
            command.channel = channel;
            return command.execute();
        }, failure);
    }
}
