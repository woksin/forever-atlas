// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';

type LoadCommand = { execute: () => Promise<{ isSuccess: boolean; response?: { toString: () => string } }> };

@injectable()
export class LoadWorkshopDemoButtonViewModel {
    busy = false;
    failed = false;

    async load(command: LoadCommand, onLoaded: (workspaceId: string) => void) {
        this.busy = true;
        this.failed = false;
        try {
            const result = await command.execute();
            if (result.isSuccess && result.response) onLoaded(result.response.toString());
            else this.failed = true;
        } catch {
            this.failed = true;
        } finally {
            this.busy = false;
        }
    }
}
