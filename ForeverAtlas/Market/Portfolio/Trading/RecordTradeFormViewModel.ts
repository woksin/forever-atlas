// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { TradeSide } from '../TradeSide';
import type { RecordManualTrade } from './Trading';

export type TradeValues = {
    workspaceId: Guid; marketKey: string; itemId: number; itemName: string; side: TradeSide;
    quantity: number; unitPriceCopper: number; feesCopper: number; note?: string;
};

export type TradeMessages = { recorded: string; failed: string; refused: string };

/** Records one manual trade and keeps the busy flag and the outcome message of that command. */
@injectable()
export class RecordTradeFormViewModel {
    busy = false;
    message: { severity: 'success' | 'error'; text: string } | undefined = undefined;

    /** Resolves to whether the trade was recorded, so the form can clear its inputs. */
    async record(command: RecordManualTrade, values: TradeValues, messages: TradeMessages): Promise<boolean> {
        if (this.busy) return false;
        this.busy = true;
        this.message = undefined;
        try {
            command.workspaceId = values.workspaceId;
            command.marketKey = values.marketKey;
            command.itemId = values.itemId;
            command.itemName = values.itemName;
            command.side = values.side;
            command.quantity = values.quantity;
            command.unitPriceCopper = values.unitPriceCopper;
            command.feesCopper = values.feesCopper;
            command.note = values.note as never;
            const result = await command.execute();
            if (result.isSuccess) {
                this.message = { severity: 'success', text: messages.recorded };
                return true;
            }
            this.message = { severity: 'error', text: result.isValid ? messages.failed : messages.refused };
            return false;
        } catch {
            this.message = { severity: 'error', text: messages.failed };
            return false;
        } finally {
            this.busy = false;
        }
    }
}
