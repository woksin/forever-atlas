// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ArcClientFactory } from '@cratis/arc.react';
import { injectable } from 'tsyringe';
import { GetBackupOverview, type BackupOverview } from './BackupOverview';
import type { PrepareWorkspaceBackups } from './Preparing/Preparing';

const root = '/api/storage/workspace-backups';
const options = { headers: { 'X-Forever-Atlas-Request': '1' }, cache: 'no-store', redirect: 'error' } as const;

export type BackupPreferences = BackupOverview['preferences'];
export type BackupPoint = BackupOverview['points'][number];
type Notice = 'saved' | 'prepared' | 'changeFailed' | 'prepareFailed';

const readOverview = async (query: GetBackupOverview): Promise<BackupOverview> => {
    const result = await query.perform();
    if (!result.isSuccess) throw new Error();
    return result.data;
};

/** Holds the backup overview, the preference draft, the change outcome and the restore point being previewed. */
@injectable()
export class LocalBackupsCardViewModel {
    overview: BackupOverview | undefined = undefined;
    draft: BackupPreferences | undefined = undefined;
    unavailable = false;
    busy = false;
    notice: Notice | undefined = undefined;
    point: BackupPoint | undefined = undefined;

    get preferences() {
        return this.draft ?? this.overview?.preferences;
    }

    get validInterval() {
        const preferences = this.preferences;
        return preferences !== undefined && Number.isInteger(preferences.intervalDays) && preferences.intervalDays >= 1 && preferences.intervalDays <= 365;
    }

    get validKeep() {
        const preferences = this.preferences;
        return preferences !== undefined && Number.isInteger(preferences.keepLast) && preferences.keepLast >= 1 && preferences.keepLast <= 30;
    }

    get valid() {
        return this.validInterval && this.validKeep;
    }

    /** Only a restore point that is still ready can be previewed. */
    get currentPoint() {
        return this.overview?.points.find(known => known.id.toString() === this.point?.id.toString() && known.status === 'ready');
    }

    /** Reads the overview now and every 30 seconds; the returned function stops it. */
    watch(clientFactory: ArcClientFactory) {
        const query = clientFactory.create(GetBackupOverview);
        const load = () => {
            const request = readOverview(query);
            const signal = query.abortController?.signal;
            void request.then(result => {
                if (signal?.aborted) return;
                this.overview = result;
                this.unavailable = false;
            }).catch(() => { if (!signal?.aborted) this.unavailable = true; });
        };
        load();
        const timer = window.setInterval(load, 30_000);
        return () => { query.abortController?.abort(); window.clearInterval(timer); };
    }

    edit(patch: Partial<BackupPreferences>) {
        if (this.preferences) this.draft = { ...this.preferences, ...patch };
    }

    select(point: BackupPoint | undefined) {
        this.point = point;
    }

    async save(clientFactory: ArcClientFactory | undefined) {
        const preferences = this.preferences;
        await this.change('save', clientFactory, async () => (await fetch(`${root}/preferences`, {
            ...options, method: 'PUT', headers: { ...options.headers, 'Content-Type': 'application/json' }, body: JSON.stringify(preferences)
        })).ok);
    }

    async prepare(command: PrepareWorkspaceBackups, clientFactory: ArcClientFactory | undefined) {
        await this.change('prepare', clientFactory, async () => (await command.execute()).isSuccess);
    }

    private async change(kind: 'save' | 'prepare', clientFactory: ArcClientFactory | undefined, send: () => Promise<boolean>) {
        if (this.busy || !this.preferences || !clientFactory) return;
        this.busy = true;
        this.notice = undefined;
        try {
            const succeeded = await send();
            if (!succeeded) { this.notice = kind === 'save' ? 'changeFailed' : 'prepareFailed'; }
            else { if (kind === 'save') this.draft = undefined; this.notice = kind === 'save' ? 'saved' : 'prepared'; }
            this.overview = await readOverview(clientFactory.create(GetBackupOverview));
        } catch {
            this.notice = kind === 'save' ? 'changeFailed' : 'prepareFailed';
        } finally { this.busy = false; }
    }
}
