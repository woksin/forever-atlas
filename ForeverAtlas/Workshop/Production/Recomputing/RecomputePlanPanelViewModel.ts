// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { RecomputeProductionPlan } from './Recomputing';

type Replacement = { workspaceId: Guid; planId: Guid; revision: Guid; fingerprint: string };

@injectable()
export class RecomputePlanPanelViewModel {
    readonly command: CommandFeedback = idleFeedback();

    canApply(isPreviewing: boolean) {
        return !isPreviewing && !this.command.busy && !this.command.succeeded;
    }

    async apply(isPreviewing: boolean, replacement: Replacement | undefined, command: Pick<RecomputeProductionPlan, 'execute'>,
        setValues: (values: Replacement) => void, failure: string) {
        if (!replacement || !this.canApply(isPreviewing)) return;
        await performCommand(this.command, () => {
            setValues(replacement);
            return command.execute();
        }, failure);
    }
}
