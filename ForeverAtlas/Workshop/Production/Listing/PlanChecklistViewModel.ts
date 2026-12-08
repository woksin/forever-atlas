// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';

@injectable()
export class PlanChecklistViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    tick(update: (stepIndex: number, isCompleted: boolean) => Promise<{ isSuccess: boolean }>,
        stepIndex: number, isCompleted: boolean, failure: string) {
        return performCommand(this.command, () => update(stepIndex, isCompleted), failure);
    }
}
