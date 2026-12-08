// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetSellMarketFees } from '../Fees/Fees';
import type { SetSellKeepItem } from '../Keeping/Keeping';
import type { SetSellThresholds } from '../Thresholds/Thresholds';
import type { SetObservedVendorPrice } from '../Vendor/Vendor';

/** Saves the sell evidence thresholds and keeps the busy, saved and refusal state of that command. */
@injectable()
export class SellThresholdEditorViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    save(command: SetSellThresholds, workspaceId: Guid, maxAgeHours: number, minimumConfidence: string, includeFixture: boolean, failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.maxAgeHours = maxAgeHours;
            command.minimumConfidence = minimumConfidence;
            command.includeFixture = includeFixture;
            return command.execute();
        }, failure);
    }
}

/** Keeps or releases items from selling and keeps the busy and refusal state of that command. */
@injectable()
export class SellKeepListViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    /** Resolves to whether the server accepted the change. */
    setKeep(command: SetSellKeepItem, workspaceId: Guid, itemId: number, keep: boolean, failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.itemId = itemId;
            command.keep = keep;
            return command.execute();
        }, failure);
    }
}

/** Records or clears one market's fee evidence and keeps the busy, saved and refusal state of that command. */
@injectable()
export class SellFeesViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    save(command: SetSellMarketFees, workspaceId: Guid, market: string, values: { cut: string; deposit: string; source: string }, remove: boolean, failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.market = market;
            command.cutBasisPoints = (remove ? undefined : Number(values.cut)) as never;
            command.depositCopper = (remove || !values.deposit.trim() ? undefined : Number(values.deposit)) as never;
            command.source = remove ? '' : values.source;
            return command.execute();
        }, failure);
    }
}

/** Records or clears one observed vendor price and keeps the busy, saved and refusal state of that command. */
@injectable()
export class SellVendorPricesViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    save(command: SetObservedVendorPrice, workspaceId: Guid, market: string, values: { item: string; price: string; source: string }, remove: boolean, failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.market = market;
            command.itemId = Number(values.item);
            command.unitCopper = (remove ? undefined : Number(values.price)) as never;
            command.source = remove ? '' : values.source;
            return command.execute();
        }, failure);
    }
}
