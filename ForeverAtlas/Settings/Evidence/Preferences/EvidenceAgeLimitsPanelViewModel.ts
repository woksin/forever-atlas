// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { clampAgeHours, evidenceSources, type EvidenceAgeHours } from '../../../Design/evidence';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetEvidenceAgeLimits } from './Preferences';

const toDraft = (hours: EvidenceAgeHours): Record<string, string> => Object.fromEntries(evidenceSources.map(source => [source, String(hours[source])]));

/** Holds the per-source evidence age drafts of the workspace and the feedback of saving or resetting them. */
@injectable()
export class EvidenceAgeLimitsPanelViewModel {
    draft: Record<string, string> = {};
    readonly saving = idleFeedback();

    get isValid() {
        return evidenceSources.every(source => /^-?\d+$/.test(this.draft[source] ?? ''));
    }

    get busy() {
        return this.saving.busy;
    }

    get error() {
        return this.saving.errors.join(' ') || undefined;
    }

    /** Starts the drafts over from the stored limits. */
    load(hours: EvidenceAgeHours) {
        this.draft = toDraft(hours);
    }

    set(source: string, value: string) {
        this.draft = { ...this.draft, [source]: value };
    }

    /** Saves the drafts, each clamped to its allowed range. */
    submit(command: SetEvidenceAgeLimits, workspaceId: SetEvidenceAgeLimits['workspaceId'], failure: string) {
        if (!this.isValid || this.busy) return Promise.resolve();
        const hours = Object.fromEntries(evidenceSources.map(source => [source, clampAgeHours(source, Number(this.draft[source]))])) as EvidenceAgeHours;
        return this.save(hours, command, workspaceId, failure);
    }

    async save(hours: EvidenceAgeHours, command: SetEvidenceAgeLimits, workspaceId: SetEvidenceAgeLimits['workspaceId'], failure: string) {
        const done = await performCommand(this.saving, () => {
            command.workspaceId = workspaceId;
            for (const source of evidenceSources) command[source] = hours[source];
            return command.execute();
        }, failure);
        if (done) this.draft = toDraft(hours);
    }
}
