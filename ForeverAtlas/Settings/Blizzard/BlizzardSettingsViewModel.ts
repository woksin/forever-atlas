// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import type { RunBlizzardProbe } from './Probing/Probing';
import { BlizzardStatus, ProfileReading, profileApi } from './Profile/profileApi';

/** Holds what Blizzard reports for the workspace (probe results, link, profile reading) and runs its actions one at a time. */
@injectable()
export class BlizzardSettingsViewModel {
    status: BlizzardStatus | undefined = undefined;
    reading: ProfileReading | undefined = undefined;
    busy = true;
    failure = false;

    private lifetime: AbortController | null = null;

    /** Reads the status for `workspace`; the returned function cancels it. */
    watch(workspace: string | undefined) {
        const controller = new AbortController();
        this.lifetime = controller;
        void profileApi.status(workspace, controller.signal).then(status => { this.status = status; }, () => {
            if (!controller.signal.aborted) this.failure = true;
        }).finally(() => { if (!controller.signal.aborted) this.busy = false; });
        return () => controller.abort();
    }

    reload(workspace: string | undefined) {
        return this.run(signal => this.read(workspace, signal));
    }

    /** Sends the user to Blizzard to link their account, once they have confirmed. */
    async start(workspace: string | undefined, confirmed: () => Promise<boolean>) {
        if (!workspace || !await confirmed()) return;
        await this.run(async signal => {
            const { authorizationUrl } = await profileApi.begin(workspace, signal);
            window.location.assign(authorizationUrl);
        });
    }

    probe(workspace: string | undefined, command: RunBlizzardProbe) {
        return this.run(async signal => {
            const outcome = await command.execute();
            if (!outcome.isSuccess || !outcome.response?.completed) throw new Error('Probe not completed');
            await this.read(workspace, signal);
        });
    }

    unlink(workspace: string) {
        return this.run(async signal => {
            await profileApi.unlink(workspace, signal);
            this.reading = undefined;
            await this.read(workspace, signal);
        });
    }

    readProfile(workspace: string) {
        return this.run(async signal => {
            this.reading = undefined;
            this.reading = await profileApi.suggestions(workspace, signal);
        });
    }

    private async read(workspace: string | undefined, signal: AbortSignal) {
        this.status = await profileApi.status(workspace, signal);
    }

    private async run(action: (signal: AbortSignal) => Promise<void>) {
        const signal = this.lifetime?.signal;
        if (!signal || signal.aborted || this.busy) return;
        this.busy = true;
        this.failure = false;
        try { await action(signal); }
        catch { if (!signal.aborted) this.failure = true; }
        finally { if (!signal.aborted) this.busy = false; }
    }
}
