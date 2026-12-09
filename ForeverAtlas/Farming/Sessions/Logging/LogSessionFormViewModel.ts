// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import { FarmCostCategory } from '../FarmCostCategory';
import { LogFarmSession, LoggedCost, LoggedFarmSession, LoggedLoot } from './Logging';

export interface LoggedSessionDraft {
    workspaceId: string;
    characterId: string;
    routeId: string;
    startedAt: Date;
    endedAt: Date;
    inactiveMinutes: number;
    rawGold: number;
    repairs: number;
    note: string;
    loot: { itemId: number; itemName: string; quantity: number }[];
}

/** Issues the after-the-fact session log and keeps its busy and refusal state. */
@injectable()
export class LogSessionFormViewModel {
    readonly feedback = idleFeedback();

    get busy() { return this.feedback.busy; }
    get error() { return this.feedback.errors.join(' ') || undefined; }

    log(command: LogFarmSession, draft: LoggedSessionDraft, failure: string) {
        return performCommand(this.feedback, () => {
            const session = new LoggedFarmSession();
            session.characterId = (draft.characterId ? Guid.parse(draft.characterId) : undefined) as never;
            session.routeId = (draft.routeId || undefined) as never;
            session.startedAt = draft.startedAt;
            session.endedAt = draft.endedAt;
            session.inactiveSeconds = draft.inactiveMinutes * 60;
            session.rawGold = (draft.rawGold || undefined) as never;
            session.loot = draft.loot.map(line => Object.assign(new LoggedLoot(), line));
            session.costs = draft.repairs ? [Object.assign(new LoggedCost(), { category: FarmCostCategory.repairs, amount: draft.repairs })] : [];
            session.note = (draft.note.trim() || undefined) as never;
            command.workspaceId = Guid.parse(draft.workspaceId) as never;
            command.session = session;
            return command.execute();
        }, failure);
    }
}
