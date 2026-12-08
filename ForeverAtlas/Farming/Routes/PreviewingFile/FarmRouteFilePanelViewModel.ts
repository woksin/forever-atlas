// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { ImportFarmRouteFile } from '../ImportingFile/ImportingFile';
import type { RouteDefinition } from '../ListingAuthored/RouteDefinitionDetails';
import type { PreviewFarmRouteFile } from './PreviewingFile';

@injectable()
export class FarmRouteFilePanelViewModel {
    readonly feedback = idleFeedback();
    reading = false;

    get busy() { return this.reading || this.feedback.busy; }
    get error() { return this.feedback.errors.join(' ') || undefined; }

    startReading() { this.reading = true; }
    stopReading() { this.reading = false; }
    clearError() { this.feedback.errors = []; }

    /** Previews the file content; `definition` is absent when the server answered without one. */
    async preview(command: PreviewFarmRouteFile, content: string, failure: string) {
        let definition: RouteDefinition | undefined;
        command.content = content;
        const succeeded = await performCommand(this.feedback, async () => {
            const outcome = await command.execute();
            if (outcome.isSuccess && outcome.response) definition = outcome.response;
            return outcome;
        }, failure);
        return { succeeded, definition };
    }

    /** Executes the filled-in import command, then clears its values whatever the outcome. */
    async importFile(command: ImportFarmRouteFile, clear: () => void, failure: string) {
        try {
            return await performCommand(this.feedback, () => command.execute(), failure);
        } finally {
            clear();
        }
    }
}
