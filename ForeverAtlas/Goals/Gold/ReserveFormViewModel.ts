// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Executable {
    execute(): Promise<{ isSuccess: boolean }>;
}

/** Tracks one reserve save at a time: busy, accepted, or refused/failed. */
export class ReserveFormViewModel {
    busy = false;
    succeeded = false;
    failed = false;

    /** Executes the save; returns whether it was accepted. */
    async save(command: Executable) {
        this.busy = true;
        this.succeeded = false;
        this.failed = false;
        try {
            this.succeeded = (await command.execute()).isSuccess;
        } catch {
            this.succeeded = false;
        }
        this.failed = !this.succeeded;
        this.busy = false;
        return this.succeeded;
    }
}
