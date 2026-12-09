// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { PinSectionSource } from './Sources';

/** Pins or unpins the source a section's value is taken from, one change at a time. */
export class SectionSourcesViewModel {
    busy = false;
    failed = false;

    async pin(command: PinSectionSource, characterId: Guid, section: unknown, source: string | undefined, onChanged?: () => void) {
        this.busy = true;
        this.failed = false;
        command.characterId = characterId as never;
        command.section = section as never;
        command.source = source as never;
        try {
            const outcome = await command.execute();
            this.failed = !outcome.isSuccess;
            if (outcome.isSuccess) onChanged?.();
        } catch {
            this.failed = true;
        } finally {
            this.busy = false;
        }
    }
}
