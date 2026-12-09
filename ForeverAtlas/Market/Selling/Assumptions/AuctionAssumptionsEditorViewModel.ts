// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetAuctionFeeAssumptions } from './Assumptions';

export type AssumptionValues = Pick<SetAuctionFeeAssumptions, 'cutBasisPoints' | 'depositModel' | 'depositBasisPoints' | 'flatDepositCopper'>;

/** Saves the auction fee assumptions and keeps the busy, saved and refusal state of that command. */
@injectable()
export class AuctionAssumptionsEditorViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    save(command: SetAuctionFeeAssumptions, workspaceId: Guid, values: AssumptionValues, failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.cutBasisPoints = values.cutBasisPoints;
            command.depositModel = values.depositModel;
            command.depositBasisPoints = values.depositBasisPoints;
            command.flatDepositCopper = values.flatDepositCopper;
            return command.execute();
        }, failure);
    }
}
