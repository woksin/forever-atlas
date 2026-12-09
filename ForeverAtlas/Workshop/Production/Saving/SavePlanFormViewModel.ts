// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { PreviewProductionPlanParameters } from '../Previewing/Previewing';
import type { SaveProductionPlan } from './Saving';

type SaveValues = {
    workspaceId: Guid; name: string; recipeId: number; quantity: number; marketKey: string; crafterId?: Guid; fingerprint: string;
};

@injectable()
export class SavePlanFormViewModel {
    name = '';
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    setName(value: string) {
        this.name = value;
    }

    canSubmit(disabled: boolean) {
        return !disabled && !this.busy && !!this.name.trim();
    }

    /** Resolves to the saved plan's id (absent when the server returned none), or `undefined` when nothing was saved. */
    async submit(disabled: boolean, request: PreviewProductionPlanParameters, fingerprint: string,
        command: Pick<SaveProductionPlan, 'execute'>, setValues: (values: SaveValues) => void,
        failure: string): Promise<{ planId?: Guid } | undefined> {
        if (!this.canSubmit(disabled)) return undefined;
        let planId: Guid | undefined;
        const saved = await performCommand(this.command, async () => {
            setValues({
                workspaceId: request.workspaceId, name: this.name.trim(), recipeId: request.recipeId, quantity: request.quantity,
                marketKey: request.marketKey, crafterId: request.crafterId, fingerprint,
            });
            const outcome = await command.execute();
            planId = outcome.response;
            return outcome;
        }, failure);
        return saved ? { planId } : undefined;
    }
}
