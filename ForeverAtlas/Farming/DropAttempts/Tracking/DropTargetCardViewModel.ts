// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { props } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { SetDropChanceEstimate } from '../Estimating/Estimating';
import type { MarkDropTargetObtained } from '../MarkingObtained/MarkingObtained';
import type { RecordDropAttempts } from '../RecordingAttempts/RecordingAttempts';
import type { RemoveDropTarget } from '../Removing/Removing';
import type { ReopenDropTarget } from '../Reopening/Reopening';
import type { DropTargetProgress } from './Tracking';
import { parseEstimate } from './dropAttemptText';

type Outcome = { isSuccess: boolean; validationResults?: readonly { message?: string }[] };

/** Failure sentences for the card's actions, from the module's text tree. */
export type DropCardFailures = Readonly<{
    addFailed: string; markFailed: string; reopenFailed: string; estimateFailed: string; removeFailed: string;
}>;

const estimateText = (chance: number | null | undefined) => chance == null ? '' : String(Number((chance * 100).toPrecision(10)));

/** Owns the transient form state and the command orchestration of one hunted item's card. */
@injectable()
export class DropTargetCardViewModel {
    characterId = '';
    countText = '1';
    estimateText: string;
    confirmRemove = false;
    busy = false;
    error: string | undefined = undefined;

    constructor(@props initial: { target: DropTargetProgress }) {
        this.estimateText = estimateText(initial.target.estimatedChance);
    }

    get count() {
        return /^-?\d{1,5}$/.test(this.countText) ? Number(this.countText) : 0;
    }

    get chance() {
        return parseEstimate(this.estimateText);
    }

    private get character() {
        return (this.characterId ? Guid.parse(this.characterId) : undefined) as never;
    }

    markedByHand(target: DropTargetProgress) {
        return !!target.obtained && !target.obtained.fromLootLog;
    }

    add(target: DropTargetProgress, command: RecordDropAttempts, amount: number, failures: DropCardFailures) {
        return this.run(() => {
            command.targetId = target.id;
            command.characterId = this.character;
            command.count = amount;
            return command.execute();
        }, failures.addFailed);
    }

    markObtained(target: DropTargetProgress, command: MarkDropTargetObtained, failures: DropCardFailures) {
        return this.run(() => {
            command.targetId = target.id;
            command.characterId = this.character;
            command.obtainedAt = undefined as never;
            return command.execute();
        }, failures.markFailed);
    }

    keepHunting(target: DropTargetProgress, command: ReopenDropTarget, failures: DropCardFailures) {
        return this.run(() => {
            command.targetId = target.id;
            return command.execute();
        }, failures.reopenFailed);
    }

    saveEstimate(target: DropTargetProgress, command: SetDropChanceEstimate, failures: DropCardFailures) {
        return this.run(() => {
            command.targetId = target.id;
            command.chance = (this.chance ?? undefined) as never;
            return command.execute();
        }, failures.estimateFailed);
    }

    removeTarget(target: DropTargetProgress, command: RemoveDropTarget, failures: DropCardFailures) {
        return this.run(() => {
            command.targetId = target.id;
            return command.execute();
        }, failures.removeFailed);
    }

    private async run(execute: () => Promise<Outcome>, failure: string) {
        this.busy = true;
        this.error = undefined;
        try {
            const outcome = await execute();
            if (!outcome.isSuccess) this.error = outcome.validationResults?.map(result => result.message).filter(Boolean).join(' ') || failure;
            return outcome.isSuccess;
        } catch {
            this.error = failure;
            return false;
        } finally {
            this.busy = false;
        }
    }
}
