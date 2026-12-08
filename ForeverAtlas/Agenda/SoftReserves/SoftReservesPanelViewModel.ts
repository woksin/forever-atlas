// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { trackCommandMessages } from '../commandRun';
import type { ClearSoftReserve } from './Clearing/Clearing';
import type { SetSoftReserve } from './Setting/Setting';

/** Owns the busy, refused and saved state of setting and clearing soft reserves. */
export class SoftReservesPanelViewModel {
    private readonly saving = { busy: false, errors: [] as string[] };
    private readonly clearing = { busy: false, errors: [] as string[] };
    saved = false;

    get busy() {
        return this.saving.busy || this.clearing.busy;
    }

    get failed() {
        return this.saving.errors.length > 0 || this.clearing.errors.length > 0;
    }

    async save(command: SetSoftReserve, failure: string) {
        this.saved = false;
        this.saved = await trackCommandMessages(this.saving, () => command.execute(), failure);
        return this.saved;
    }

    clear(command: ClearSoftReserve, failure: string) {
        this.saved = false;
        return trackCommandMessages(this.clearing, () => command.execute(), failure);
    }
}
