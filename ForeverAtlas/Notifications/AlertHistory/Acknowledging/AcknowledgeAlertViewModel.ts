// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';

export interface AcknowledgeAlertCommand {
    workspaceId: Guid;
    alertId: Guid;
    execute(): Promise<{ isSuccess: boolean }>;
}

/** Owns the acknowledge button's transient state for one alert. */
export class AcknowledgeAlertViewModel {
    state: 'idle' | 'saving' | 'saved' | 'failed' = 'idle';

    get inactive() {
        return this.state === 'saving' || this.state === 'saved';
    }

    async acknowledge(workspaceId: Guid, alertId: Guid, command: AcknowledgeAlertCommand) {
        this.state = 'saving';
        command.workspaceId = workspaceId;
        command.alertId = alertId;
        try {
            this.state = (await command.execute()).isSuccess ? 'saved' : 'failed';
        } catch {
            this.state = 'failed';
        }
    }
}
