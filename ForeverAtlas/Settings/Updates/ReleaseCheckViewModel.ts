// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { ReleaseChannel } from './Checking/ReleaseChannel';
import type { ReleaseCheckResult } from './Checking/Checking';
import type { ReleaseChannelPreference } from './releaseChannelPreference';

interface CheckCommand {
    channel: ReleaseChannel;
    execute(): Promise<{ isSuccess: boolean; response?: ReleaseCheckResult | null }>;
}

/** Owns one manual check for a newer release: whether it is running and what it found. */
@injectable()
export class ReleaseCheckViewModel {
    busy = false;
    outcome: ReleaseCheckResult | 'unavailable' | undefined = undefined;

    /** Asks for the newest release on `channel`; a second call while one is running is ignored. */
    async check(command: CheckCommand, channel: ReleaseChannelPreference) {
        if (this.busy) return;
        this.busy = true;
        this.outcome = undefined;
        try {
            command.channel = channel === 'beta' ? ReleaseChannel.beta : ReleaseChannel.stable;
            const result = await command.execute();
            this.outcome = result.isSuccess && result.response ? result.response : 'unavailable';
        } catch {
            this.outcome = 'unavailable';
        } finally {
            this.busy = false;
        }
    }
}
