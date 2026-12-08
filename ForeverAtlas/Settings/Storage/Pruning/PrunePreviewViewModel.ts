// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { PruneMarketAnalytics } from './Pruning';

/** The word the user types to confirm a prune. */
export const confirmationWord = 'PRUNE';

/** Holds the typed prune confirmation and the feedback of the confirmed prune. */
@injectable()
export class PrunePreviewViewModel {
    confirmation = '';
    readonly pruning = idleFeedback();

    get busy() {
        return this.pruning.busy;
    }

    get canPrune() {
        return !this.busy && this.confirmation === confirmationWord;
    }

    setConfirmation(confirmation: string) {
        this.confirmation = confirmation;
    }

    /** Prunes what the dry run with `previewToken` showed, then clears the confirmation and reads the dry run again. */
    async prune(command: PruneMarketAnalytics, previewToken: string | undefined, failure: string, reread: () => Promise<unknown>) {
        if (previewToken === undefined) return;
        await performCommand(this.pruning, () => {
            command.confirmation = this.confirmation;
            command.previewToken = previewToken;
            return command.execute();
        }, failure);
        this.confirmation = '';
        await reread();
    }
}
