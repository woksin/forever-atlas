// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

interface Command { execute(): Promise<{ isSuccess: boolean }> }

/** Tracks one save or remove of an encounter note: busy, refused, and whether the last save went through. */
export class EncounterNoteFormViewModel {
    busy = false;
    failed = false;
    saved = false;

    async save(command: Command) {
        if (this.busy) return false;
        this.saved = false;
        const succeeded = await this.run(command);
        this.saved = succeeded;
        return succeeded;
    }

    async remove(command: Command) {
        if (this.busy) return false;
        this.saved = false;
        return this.run(command);
    }

    private async run(command: Command) {
        this.busy = true;
        this.failed = false;
        try {
            const succeeded = (await command.execute()).isSuccess;
            this.failed = !succeeded;
            return succeeded;
        } catch {
            this.failed = true;
            return false;
        } finally {
            this.busy = false;
        }
    }
}
