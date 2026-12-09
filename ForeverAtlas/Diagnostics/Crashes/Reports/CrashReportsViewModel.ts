// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { CrashReports } from './Reports';

type Outcome = { isSuccess: boolean };

export interface CrashReportsQuery {
    perform(): Promise<{ isSuccess: boolean; data: CrashReports }>;
    abortController?: AbortController;
}

export interface CrashReportCommands {
    preference: { enabled: boolean; execute(): Promise<Outcome> };
    delete: { id: Guid; execute(): Promise<Outcome> };
    clear: { execute(): Promise<Outcome> };
}

const readCrashReports = async (query: CrashReportsQuery): Promise<CrashReports> => {
    const result = await query.perform();
    if (!result.isSuccess) throw new Error('Crash report store unreadable');
    return result.data;
};

/** Owns the crash-report panel's transient state; attachments belong to the parent and arrive per call. */
export class CrashReportsViewModel {
    state: CrashReports | undefined = undefined;
    viewId: string | undefined = undefined;
    busy = false;
    failed = false;
    unreadable = false;
    copied = false;

    get report() {
        return this.state?.reports.find(item => item.id.toString() === this.viewId);
    }

    /** Reads the store once; returns the cleanup that abandons it. */
    start(query: CrashReportsQuery) {
        let active = true;
        void readCrashReports(query).then(data => { if (active) this.state = data; }, () => { if (active) this.unreadable = true; });
        return () => {
            active = false;
            query.abortController?.abort();
        };
    }

    view(id: string) {
        this.viewId = id;
        this.copied = false;
    }

    refresh(query: CrashReportsQuery, attachments: string[], changeAttachments: (ids: string[]) => void) {
        return this.run(async () => {
            this.unreadable = false;
            let next: CrashReports;
            try {
                next = await readCrashReports(query);
            } catch {
                this.unreadable = true;
                throw new Error('Crash report store unreadable');
            }
            this.state = next;
            const available = new Set(next.reports.map(item => item.id.toString()));
            const retained = attachments.filter(id => available.has(id));
            if (retained.length !== attachments.length) changeAttachments(retained);
            if (this.viewId && !available.has(this.viewId)) this.viewId = undefined;
        });
    }

    setEnabled(enabled: boolean, command: CrashReportCommands['preference']) {
        return this.run(async () => {
            command.enabled = enabled;
            if (!(await command.execute()).isSuccess) throw new Error('Crash report preference unavailable');
            if (this.state) this.state = { ...this.state, enabled };
        });
    }

    /** Deletes one report, or all when no id is given; the caller has already confirmed. */
    remove(id: string | undefined, query: CrashReportsQuery, commands: Pick<CrashReportCommands, 'delete' | 'clear'>,
        attachments: string[], changeAttachments: (ids: string[]) => void) {
        return this.run(async () => {
            if (id !== undefined) commands.delete.id = Guid.parse(id);
            const result = await (id === undefined ? commands.clear : commands.delete).execute();
            if (!result.isSuccess) throw new Error('Could not delete crash reports');
            if (this.unreadable && id === undefined) {
                this.state = await readCrashReports(query);
                this.unreadable = false;
            }
            changeAttachments(id === undefined ? [] : attachments.filter(attachment => attachment !== id));
            if (this.state) this.state = { ...this.state, reports: id === undefined ? [] : this.state.reports.filter(item => item.id.toString() !== id) };
            if (id === undefined || id === this.viewId) this.viewId = undefined;
        });
    }

    copy(text: string) {
        return this.run(async () => {
            await navigator.clipboard.writeText(text);
            this.copied = true;
        });
    }

    private async run(action: () => Promise<void>) {
        this.busy = true;
        this.failed = false;
        this.copied = false;
        try {
            await action();
        } catch {
            this.failed = true;
        } finally {
            this.busy = false;
        }
    }
}
