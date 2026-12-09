// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetDealItemExclusion } from '../Excluding/Excluding';
import type { SetDealThresholds } from '../Setting/Setting';

export type ThresholdValues = Pick<SetDealThresholds, 'belowTypicalPercent' | 'maxScanAgeHours' | 'showStale' | 'minimumHistorySamples' |
    'minimumConfidence' | 'minimumProfitCopper' | 'kinds'>;

/** Saves the deal thresholds and keeps the busy, saved and refusal state of that command. */
@injectable()
export class ThresholdEditorViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    save(command: SetDealThresholds, workspaceId: Guid, values: ThresholdValues, failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.belowTypicalPercent = values.belowTypicalPercent;
            command.maxScanAgeHours = values.maxScanAgeHours;
            command.showStale = values.showStale;
            command.minimumHistorySamples = values.minimumHistorySamples;
            command.minimumConfidence = values.minimumConfidence;
            command.minimumProfitCopper = values.minimumProfitCopper;
            command.kinds = values.kinds;
            return command.execute();
        }, failure);
    }
}

/** Adds and removes excluded items and keeps the busy and refusal state of those commands. */
@injectable()
export class ExcludedItemsViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    /** Resolves to whether the server accepted the change. */
    setExcluded(command: SetDealItemExclusion, workspaceId: Guid, itemId: number, excluded: boolean, failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.itemId = itemId;
            command.excluded = excluded;
            return command.execute();
        }, failure);
    }
}
