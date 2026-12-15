// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../Design/Commands/commandFeedback';
import type { SetActivityDuration } from './Adjusting/Adjusting';
import type { SetActivityBookmark } from './Bookmarking/Bookmarking';
import type { CompleteActivity } from './Completing/Completing';
import type { DismissActivity } from './Dismissing/Dismissing';
import type { ActivityDismissalReason } from './Dismissing/ActivityDismissalReason';
import type { SnoozeActivity } from './Snoozing/Snoozing';

const shortestAssumption = 1;
const longestAssumption = 480;
const copperPerGold = 10000;
const millisecondsPerHour = 3600000;

/** The activity an action applies to, and what to do once an action went through. */
export interface ActivityActionTarget {
    workspaceId: Guid;
    activityKey: string;
    failure: string;
    onChanged: () => void;
}

/** Holds the draft outcome and assumed minutes of one suggested activity and the feedback of its actions. */
export class ActivityActionsViewModel {
    minutes = '';
    outcomeGold = '';
    readonly feedback = idleFeedback();

    get busy() {
        return this.feedback.busy;
    }

    get outcomeIsValid() {
        return this.outcomeGold.trim() === '' || Number.isFinite(Number(this.outcomeGold));
    }

    get durationIsInvalid() {
        const minutes = Number(this.minutes);
        return !!this.minutes && (!Number.isInteger(minutes) || minutes < shortestAssumption || minutes > longestAssumption);
    }

    setMinutes(minutes: string) {
        this.minutes = minutes;
    }

    setOutcomeGold(outcomeGold: string) {
        this.outcomeGold = outcomeGold;
    }

    toggleBookmark(command: SetActivityBookmark, target: ActivityActionTarget, isBookmarked: boolean) {
        return this.run(target, () => {
            this.aim(command, target).isBookmarked = !isBookmarked;
            return command.execute();
        });
    }

    snooze(command: SnoozeActivity, target: ActivityActionTarget, hours: number) {
        return this.run(target, () => {
            this.aim(command, target).until = new Date(Date.now() + hours * millisecondsPerHour);
            return command.execute();
        });
    }

    dismiss(command: DismissActivity, target: ActivityActionTarget, reason: ActivityDismissalReason, suggestionTitle: string) {
        return this.run(target, () => {
            this.aim(command, target).reason = reason;
            command.suggestionTitle = suggestionTitle;
            return command.execute();
        });
    }

    complete(command: CompleteActivity, target: ActivityActionTarget, occurrenceKey: string) {
        return this.run(target, () => {
            this.aim(command, target).occurrenceKey = occurrenceKey;
            command.enteredOutcomeCopper = this.outcomeGold.trim() === '' ? undefined as never : Math.round(Number(this.outcomeGold) * copperPerGold);
            return command.execute();
        });
    }

    adjustDuration(command: SetActivityDuration, target: ActivityActionTarget) {
        return this.run(target, () => {
            this.aim(command, target).minutes = this.minutes ? Number(this.minutes) : undefined as never;
            return command.execute();
        });
    }

    private aim<T extends { workspaceId: Guid; activityKey: string | undefined }>(command: T, target: ActivityActionTarget): T {
        command.workspaceId = target.workspaceId;
        command.activityKey = target.activityKey;
        return command;
    }

    private async run(target: ActivityActionTarget, execute: () => Promise<{ isSuccess: boolean }>) {
        if (await performCommand(this.feedback, execute, target.failure)) target.onChanged();
    }
}
