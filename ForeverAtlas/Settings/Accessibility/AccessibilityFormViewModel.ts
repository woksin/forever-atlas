// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { DisplayPreferences, defaultDisplayPreferences } from '../../Design/DisplayPreferences';
import { idleFeedback, performCommand } from '../../Design/Commands/commandFeedback';
import { contrastToServer, densityToServer, motionToServer, timeToServer } from './preferenceMapping';
import type { ResetAccessibilityPreferences } from './Resetting/Resetting';
import type { SetAccessibilityPreferences } from './Preferences/Preferences';

/** Holds the workspace display draft, whether it was saved, and the feedback of saving or resetting it. */
@injectable()
export class AccessibilityFormViewModel {
    draft: DisplayPreferences = defaultDisplayPreferences;
    saved = false;
    readonly running = idleFeedback();

    get busy() {
        return this.running.busy;
    }

    get error() {
        return this.running.errors.join(' ') || undefined;
    }

    /** Starts the draft over from what is stored (or the defaults). */
    load(initial: DisplayPreferences) {
        this.draft = initial;
    }

    change(patch: Partial<DisplayPreferences>) {
        this.draft = { ...this.draft, ...patch };
        this.saved = false;
    }

    async save(command: SetAccessibilityPreferences, workspaceId: SetAccessibilityPreferences['workspaceId'], failure: string) {
        this.saved = await performCommand(this.running, () => {
            command.workspaceId = workspaceId;
            command.reducedMotion = motionToServer[this.draft.reducedMotion];
            command.contrast = contrastToServer[this.draft.contrast];
            command.textScalePercent = this.draft.textScalePercent;
            command.timeFormat = timeToServer[this.draft.timeFormat];
            command.rowDensity = densityToServer[this.draft.rowDensity];
            command.chipIcons = this.draft.chipIcons;
            return command.execute();
        }, failure);
    }

    async reset(command: ResetAccessibilityPreferences, workspaceId: ResetAccessibilityPreferences['workspaceId'], failure: string) {
        this.saved = false;
        const done = await performCommand(this.running, () => {
            command.workspaceId = workspaceId;
            return command.execute();
        }, failure);
        if (done) this.draft = defaultDisplayPreferences;
    }
}
