// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CommandFormHandle } from '@cratis/arc.react/commands';

export class CorrectionReviewQueueViewModel {
    private readonly _lockedCorrections = new Set<string>();

    isLocked(correctionKey: string) {
        return this._lockedCorrections.has(correctionKey);
    }

    async submit(correctionKey: string, form: CommandFormHandle, fallback: string) {
        if (this.isLocked(correctionKey)) return;
        this._lockedCorrections.add(correctionKey);

        let message = fallback;
        try {
            const result = await form.execute();
            // A successful review stays locked until the live result replaces the proposed state.
            if (result.isSuccess) return { message: undefined };
            message = result.validationResults[0]?.message ?? fallback;
        } catch {
            // Do not expose exception or transport details.
        }

        this.unlock(correctionKey);
        return { message };
    }

    private unlock(correctionKey: string) {
        this._lockedCorrections.delete(correctionKey);
    }
}
