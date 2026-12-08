// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface LoadDemoCommand {
    execute(): Promise<{ isSuccess: boolean; response?: { toString(): string } | null }>;
}

/** Owns the demo-load button's transient state. */
export class LoadDemoViewModel {
    busy = false;
    failed = false;

    async load(command: LoadDemoCommand, onLoaded: (workspaceId: string) => void) {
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
