// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';

type Outcome = { isSuccess: boolean; validationResults?: readonly { message?: string }[] };

/** Owns the mounted queue editor's unsaved order and the outcome of its one save at a time. */
export class LevelingQueueViewModel {
    draft: Guid[] | undefined = undefined;
    // No numeric value matches a character option. Changing it on add resets the picker's remembered selection without remounting it.
    addVersion = 0;
    busy = false;
    succeeded = false;
    errors: string[] = [];

    /** The unsaved order limited to characters still on the roster, otherwise the saved order. */
    orderFor(saved: readonly Guid[], rosterIds: ReadonlySet<string>) {
        return this.draft?.filter(id => rosterIds.has(id.toString())) ?? [...saved];
    }

    hasChanges(order: readonly Guid[], saved: readonly Guid[]) {
        return order.length !== saved.length || order.some((id, index) => id.toString() !== saved[index]?.toString());
    }

    move(order: readonly Guid[], index: number, offset: number) {
        const next = [...order];
        next.splice(index + offset, 0, ...next.splice(index, 1));
        this.draft = next;
    }

    remove(order: readonly Guid[], id: Guid) {
        this.draft = order.filter(other => other.toString() !== id.toString());
    }

    add(order: readonly Guid[], id: Guid) {
        this.draft = [...order, id];
        this.addVersion += 1;
    }

    discard() {
        this.draft = undefined;
    }

    /** Saves the order; refusals show the server's messages, or the fallback sentence when it gave none. */
    async save(command: { execute(): Promise<Outcome> }, prepare: () => void, fallback: string) {
        if (this.busy) return false;
        this.busy = true;
        this.succeeded = false;
        this.errors = [];
        try {
            prepare();
            const outcome = await command.execute();
            if (outcome.isSuccess) {
                this.succeeded = true;
                this.draft = undefined;
                return true;
            }
            const messages = (outcome.validationResults ?? []).map(result => result.message).filter((message): message is string => !!message);
            this.errors = messages.length > 0 ? messages : [fallback];
            return false;
        } catch {
            this.errors = [fallback];
            return false;
        } finally {
            this.busy = false;
        }
    }
}
