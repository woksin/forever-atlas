// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { fromLocalInput, parseGoldToCopper, toLocalInput } from '../../../Farming/money';
import { CashDirection } from '../../CashDirection';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import { LedgerCategory } from '../../LedgerCategory';
import type { RecordLedgerEntry } from './Recording';

/** The draft of one manually recorded cash movement and the outcome of recording it. */
export class RecordEntryFormViewModel {
    characterId = '';
    direction: CashDirection = CashDirection.income;
    category: LedgerCategory = LedgerCategory.other;
    amountText = '';
    whenText = toLocalInput(new Date());
    description = '';
    recorded = false;
    feedback = idleFeedback();
    private initialised = false;

    handleProps(props: { initialCharacterId?: string; prefill?: { direction: 'income' | 'expense'; amountText: string; description: string } }) {
        // Live prop changes must not overwrite the draft the user is typing.
        if (this.initialised) return;
        this.initialised = true;
        this.characterId = props.initialCharacterId ?? '';
        if (!props.prefill) return;
        this.direction = props.prefill.direction === 'expense' ? CashDirection.expense : CashDirection.income;
        this.amountText = props.prefill.amountText;
        this.description = props.prefill.description;
    }

    get amount() {
        return parseGoldToCopper(this.amountText);
    }

    get happenedAt() {
        return fromLocalInput(this.whenText);
    }

    get isValid() {
        return !!this.amount && !!this.happenedAt;
    }

    async record(command: RecordLedgerEntry, workspaceId: string, failure: string) {
        if (!this.isValid) return false;
        this.recorded = false;
        const done = await performCommand(this.feedback, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = (this.characterId ? Guid.parse(this.characterId) : undefined) as never;
            command.direction = this.direction;
            command.category = this.category;
            command.amount = this.amount as never;
            command.happenedAt = this.happenedAt!;
            command.description = (this.description.trim() || undefined) as never;
            return command.execute();
        }, failure);
        if (done) {
            this.recorded = true;
            this.amountText = '';
            this.description = '';
        }
        return done;
    }
}
