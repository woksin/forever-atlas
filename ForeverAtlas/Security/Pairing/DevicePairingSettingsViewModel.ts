// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { createPairingCode } from './pairingApi';

type Outcome = { isSuccess: boolean; response?: { applied: boolean } | null };

export interface LanAccessCommand {
    enabled: boolean;
    execute(): Promise<Outcome>;
}

export interface RevokeDeviceCommand {
    deviceId: Guid;
    execute(): Promise<Outcome>;
}

export interface PairingMessages {
    failed: string;
    restrictionNotSaved: string;
}

/** Owns the transient state of the LAN pairing settings; the paired-device list stays a live query. */
export class DevicePairingSettingsViewModel {
    busy = false;
    failure: string | undefined = undefined;
    code: string | undefined = undefined;

    changeAccess(currentlyEnabled: boolean, command: LanAccessCommand, refresh: () => Promise<unknown>, messages: PairingMessages) {
        return this.run(messages, async () => {
            const enable = !currentlyEnabled;
            command.enabled = enable;
            const outcome = await command.execute();
            if (!enable || outcome.response?.applied) this.code = undefined;
            if (!outcome.isSuccess || !outcome.response?.applied)
                this.failure = !enable && outcome.response?.applied === false ? messages.restrictionNotSaved : messages.failed;
            await refresh();
        });
    }

    /** Revokes a device the user already confirmed. */
    revoke(deviceId: Guid, command: RevokeDeviceCommand, refresh: () => Promise<unknown>, messages: PairingMessages) {
        return this.run(messages, async () => {
            command.deviceId = deviceId;
            const outcome = await command.execute();
            if (!outcome.isSuccess || !outcome.response?.applied)
                this.failure = outcome.response?.applied === false ? messages.restrictionNotSaved : messages.failed;
            await refresh();
        });
    }

    issueCode(messages: PairingMessages) {
        return this.run(messages, async () => {
            this.code = undefined;
            this.code = await createPairingCode();
        });
    }

    reload(refresh: () => Promise<unknown>, messages: PairingMessages) {
        return this.run(messages, async () => { await refresh(); });
    }

    private async run(messages: PairingMessages, action: () => Promise<void>) {
        this.busy = true;
        this.failure = undefined;
        try {
            await action();
        } catch {
            this.failure ??= messages.failed;
        } finally {
            this.busy = false;
        }
    }
}
