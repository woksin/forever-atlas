// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { LinkRecommendationFarmSession } from './LinkingFarmSession';

/** Holds the chosen finished session and the state of confirming and saving its link to a recommendation. */
export class SessionPickerViewModel {
    selectedId = '';
    confirming = false;
    confirmationFailed = false;
    readonly linking = idleFeedback();
    private mounted = false;

    get busy() {
        return this.confirming || this.linking.busy || this.linking.succeeded;
    }

    select(id: string) {
        this.selectedId = id;
    }

    /** Marks the picker as on screen; the returned function marks it gone, so a late confirmation does nothing. */
    mount() {
        this.mounted = true;
        return () => { this.mounted = false; };
    }

    /** Asks for confirmation (`confirm` resolves with the answer), then links the session. */
    async link(command: LinkRecommendationFarmSession, target: { workspaceId: Guid; recommendationId: Guid; farmSessionId?: Guid },
        confirm: () => Promise<boolean>, failure: string) {
        if (!target.farmSessionId || this.busy) return;
        this.confirming = true;
        this.confirmationFailed = false;
        try {
            if (!await confirm() || !this.mounted) return;
            command.workspaceId = target.workspaceId;
            command.recommendationId = target.recommendationId;
            command.farmSessionId = target.farmSessionId;
            command.confirmed = true;
            await performCommand(this.linking, () => command.execute(), failure);
        } catch {
            if (this.mounted) this.confirmationFailed = true;
        } finally {
            if (this.mounted) this.confirming = false;
        }
    }
}
