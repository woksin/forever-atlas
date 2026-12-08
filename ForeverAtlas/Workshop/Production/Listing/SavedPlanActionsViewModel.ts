// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { ArchiveProductionPlan } from '../Archiving/Archiving';
import type { RenameProductionPlan } from '../Renaming/Renaming';

type Plan = { workspaceId: Guid; planId: Guid };

@injectable()
export class SavedPlanActionsViewModel {
    draft: string | undefined = undefined;
    confirming = false;
    confirmationFailed = false;
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy || this.confirming;
    }

    setDraft(value: string) {
        this.draft = value;
    }

    canRename(savedName: string) {
        return !this.busy && !!this.draft?.trim() && this.draft.trim() !== savedName;
    }

    async rename(plan: Plan, command: Pick<RenameProductionPlan, 'execute'>,
        setValues: (values: Plan & { name: string }) => void, failure: string) {
        if (this.busy || !this.draft?.trim()) return;
        const name = this.draft.trim();
        const done = await performCommand(this.command, () => {
            setValues({ ...plan, name });
            return command.execute();
        }, failure);
        if (done) this.draft = undefined;
    }

    async archive(plan: Plan, command: Pick<ArchiveProductionPlan, 'execute'>, setValues: (values: Plan) => void,
        confirm: () => Promise<boolean>, failure: string) {
        if (this.busy) return;
        this.confirming = true;
        this.confirmationFailed = false;
        try {
            if (!await confirm()) return;
            await performCommand(this.command, () => {
                setValues(plan);
                return command.execute();
            }, failure);
        } catch {
            this.confirmationFailed = true;
        } finally {
            this.confirming = false;
        }
    }
}
